#region Purpose
// Run the TimeWarp.State test suite
#endregion
#region Design
// Standalone runs use the same Release build as the pipeline. scripts/test.cs
// restores Fixie and runs the unit suites against that build.
// E2E stays on scripts/e2e.cs (needs a running SUT).
#endregion

namespace DevCli.Commands;

[NuruRoute("test", Description = "Run the test suite")]
internal sealed class TestCommand : ICommand<Unit>
{
  internal bool ReleaseBuilt { get; init; }

  internal sealed class Handler : IRequestHandler<TestCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(TestCommand command, CancellationToken ct)
    {
      string? repoRoot = Git.FindRoot();
      if (repoRoot is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string testRunner = Path.Combine(repoRoot, "scripts", "test.cs");
      if (!File.Exists(testRunner))
      {
        Terminal.WriteErrorLine($"Test runner not found: {testRunner}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (!command.ReleaseBuilt)
      {
        await new BuildCommand.Handler(Terminal).Handle(new BuildCommand(), ct);
        if (Environment.ExitCode != 0)
        {
          return Unit.Value;
        }
      }

      Terminal.WriteLine("Running test suite...");

      int exitCode = await DotNet.Builder()
        .WithArguments("run", "--file", testRunner)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .RunAsync(ct);

      if (exitCode != 0)
      {
        Terminal.WriteErrorLine("Tests failed!".Red());
        Environment.ExitCode = exitCode;
        return Unit.Value;
      }

      Terminal.WriteLine("\nTests completed successfully!".Green());
      return Unit.Value;
    }
  }
}
