#region Purpose
// Build TimeWarp.State source and tests in Release
#endregion
#region Design
// The solution excludes sample 00 auto. verify-samples restores it from local packages after pack.
#endregion

namespace DevCli.Commands;

[NuruRoute("build", Description = "Build source, tests, and project-referenced samples")]
internal sealed class BuildCommand : ICommand<Unit>
{
  [Option("clean", "c", Description = "Clean before building")]
  public bool Clean { get; set; }

  [Option("quiet", "q", Description = "Hide build output unless the command fails")]
  public bool Quiet { get; set; }

  internal sealed class Handler : IRequestHandler<BuildCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private BuildCommand CommandBuildCommand = null!;
    private CancellationToken CtCancellationToken;
    private string RepoRoot = null!;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(BuildCommand command, CancellationToken ct)
    {
      CommandBuildCommand = command;
      CtCancellationToken = ct;

      if (!FindRepoRoot())
      {
        return Unit.Value;
      }

      if (!await CleanAsync())
      {
        return Unit.Value;
      }

      if (!await BuildAsync())
      {
        return Unit.Value;
      }

      Terminal.WriteLine("\nBuild completed successfully!".Green());
      return Unit.Value;
    }

    private bool FindRepoRoot()
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return false;
      }

      RepoRoot = root;
      Terminal.WriteLine($"Building repository at {RepoRoot}...");
      return true;
    }

    private async Task<bool> CleanAsync()
    {
      if (!CommandBuildCommand.Clean)
      {
        return true;
      }

      string solutionFile = Path.Combine(RepoRoot, "timewarp-state.slnx");
      Terminal.WriteLine($"\nCleaning {solutionFile}...");
      CommandResult commandResult = DotNet.Clean()
        .WithProject(solutionFile)
        .WithNoValidation()
        .Build();

      return await ExecuteAsync(commandResult, "Clean failed!");
    }

    private async Task<bool> BuildAsync()
    {
      string solutionFile = Path.Combine(RepoRoot, "timewarp-state.slnx");
      Terminal.WriteLine($"\nBuilding {solutionFile}...");
      CommandResult commandResult = DotNet.Build()
        .WithProject(solutionFile)
        .WithConfiguration("Release")
        .WithNoValidation()
        .Build();

      return await ExecuteAsync(commandResult, "Build failed!");
    }

    private async Task<bool> ExecuteAsync(CommandResult commandResult, string failureMessage)
    {
      if (CommandBuildCommand.Quiet)
      {
        CommandOutput commandOutput = await commandResult.CaptureAsync(CtCancellationToken);
        if (!commandOutput.Success)
        {
          Terminal.WriteErrorLine(commandOutput.Combined);
          Terminal.WriteErrorLine(failureMessage.Red());
          Environment.ExitCode = 1;
          return false;
        }

        return true;
      }

      int exitCode = await commandResult.RunAsync(CtCancellationToken);
      if (exitCode != 0)
      {
        Terminal.WriteErrorLine(failureMessage.Red());
        Environment.ExitCode = exitCode;
        return false;
      }

      return true;
    }
  }
}
