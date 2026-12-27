#region Purpose
// Mode-aware CI/CD pipeline for TimeWarp.State
#endregion
#region Design
// PR/merge: classify → assert-version-ssot → clean → build → test → e2e → verify-samples.
// Classify is the shared PullRequestBuildClassifier (TimeWarp.Nuru.DevCli). On a pull
// request that changes only declared non-build paths (kanban, documentation, ...) it
// prints its message and the run exits 0 without building. Every other event builds.
// workflow.yml has no paths filter on pull_request, so every pull request reports CI.
// On a skip, requires_build=false goes to GITHUB_OUTPUT so the workflow's coverage and
// Packages-* uploads skip too. Packed root files (readme.md, assets/logo.png) are
// declared in .tools/timewarp/dev-cli/dev.jsonc under pullRequestBuild.buildPaths, not here.
// verify-samples packs, then restores sample 00 auto from artifacts/packages.
// The other samples ProjectReference source and are part of timewarp-state.slnx.
// Release: ReleasePipeline (workflow/release-pipeline.cs) promotes the CI Packages-* artifact — no rebuild.
// source/Directory.Build.props <Version> is the one version literal (pack / check-version / release).
// msbuild/repository.props derives TimeWarpStateVersion (CPM / sample 00 auto) from it;
// RepoVersionService.AssertVersionSsot checks the evaluated value is non-empty and equal. why: task 165
// The stages live in workflow/pr-pipeline.cs, shared with `dev ci` (the local run that writes the CI note
// the workflow's fast-path gate reads; see documentation/dev-ops/local-ci.md).
// Both pipelines return a PipelineResult; this handler is the only place that sets the final
// Environment.ExitCode. The NuGet API key comes from --api-key or NUGET_API_KEY (CI uses the env var
// so the key stays off the dev argv; see workflow/nuget-push-service.cs for the remaining exposure).

// GitHub Actions step output; absent on a local run.
#endregion

namespace DevCli.Commands;

[NuruRoute("workflow", Description = "Execute full CI/CD pipeline (mode-aware)")]
internal sealed class WorkflowCommand : ICommand<Unit>
{
  internal const string ApiKeyEnvironmentVariable = "NUGET_API_KEY";

  [Option("mode", "m", Description = "CI mode: pr, merge, or release (auto-detected from GITHUB_EVENT_NAME)")]
  public string? Mode { get; set; }

  [Option("api-key", "k", Description = "NuGet API key for publishing (prefer the NUGET_API_KEY env var; argv is visible in the process list)")]
  public string? ApiKey { get; set; }

  internal sealed class Handler : IRequestHandler<WorkflowCommand, Unit>
  {
    private readonly PipelineConsole OutputPipelineConsole;
    private readonly ITerminal Terminal;
    private readonly IRepoCleanService RepoCleanService;
    private readonly NuGetVersionService NuGetVersionService;
    private readonly IRepoConfigService RepoConfigService;
    private readonly IPackableProjectService PackableProjectService;

    public Handler
    (
      ITerminal terminal,
      IRepoCleanService repoCleanService,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService
    )
    {
      Terminal = terminal;
      OutputPipelineConsole = new PipelineConsole(terminal);
      RepoCleanService = repoCleanService;
      NuGetVersionService = nuGetVersionService;
      RepoConfigService = repoConfigService;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(WorkflowCommand command, CancellationToken ct)
    {
      string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
      CiMode ciMode = CiModeDetector.DetermineMode(command.Mode, eventName);
      if (string.IsNullOrEmpty(command.Mode))
      {
        Terminal.WriteLine($"Detected GITHUB_EVENT_NAME: {eventName ?? "(not set)"} -> Mode: {ciMode}");
      }

      Terminal.WriteLine($"\nCI/CD Pipeline — Mode: {ciMode}\n".Cyan());

      PipelineResult pipelineResult = await RunAsync(ciMode, command, ct);
      Environment.ExitCode = pipelineResult.Succeeded ? 0 : 1;
      return Unit.Value;
    }

    private async Task<PipelineResult> RunAsync(CiMode ciMode, WorkflowCommand workflowCommand, CancellationToken cancellationToken)
    {
      string? repoRoot = Git.FindRoot();
      if (repoRoot is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        return OutputPipelineConsole.Abort("repository root not found");
      }

      if (ciMode != CiMode.Release)
      {
        return await RunPrAsync(repoRoot, cancellationToken);
      }

      string? apiKey = string.IsNullOrEmpty(workflowCommand.ApiKey)
        ? Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable)
        : workflowCommand.ApiKey;
      CheckVersionCommand.Handler checkVersionHandler = new(Terminal, NuGetVersionService, RepoConfigService, PackableProjectService);
      return await new ReleasePipeline(OutputPipelineConsole, checkVersionHandler, PackableProjectService).RunAsync(repoRoot, apiKey, cancellationToken);
    }

    private async Task<PipelineResult> RunPrAsync(string repoRoot, CancellationToken cancellationToken)
    {
      PullRequestBuildDecision pullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(repoRoot, cancellationToken);
      Terminal.WriteLine(pullRequestBuildDecision.Message);
      if (!pullRequestBuildDecision.RequiresBuild)
      {
        await WriteSkipOutputAsync(cancellationToken);
        return PipelineResult.SuccessPipelineResult;
      }

      return await new PrPipeline(OutputPipelineConsole, RepoCleanService, PackableProjectService).RunAsync(repoRoot, cancellationToken);
    }

    private static async Task WriteSkipOutputAsync(CancellationToken cancellationToken)
    {
      string? outputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
      if (!string.IsNullOrEmpty(outputPath))
      {
        await File.AppendAllTextAsync(outputPath, "requires_build=false\n", cancellationToken);
      }
    }
  }
}
