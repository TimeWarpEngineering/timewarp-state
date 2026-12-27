#region Purpose
// Release half of `dev workflow`: tag-gate → check-version → locate-run → download-artifact → verify → push.
#endregion

#region Design
// Promotes the CI Packages-* artifact (Nuru 458 / Ganda 209); no rebuild. Returns a PipelineResult and never
// touches Environment.ExitCode itself (check-version still reports through it; PipelineConsole.RunStepAsync
// reads it). Any exception from a service, including cancellation, aborts with the step that was running.
// The version comes from AssertVersionSsot once and is passed to verify and push.
// A check-version that finishes non-zero aborts with CheckVersionAbort.FormatAbortReason (from the handler's
// Outcome), so only AlreadyReleased says "version already released"; cancel and throw name themselves.
// The packable-set lookup sets CurrentStep before it runs so its failures are not blamed on check-version.
// Locate-run may promote the artifact of a green commit HEAD is only kanban-only commits past (task 133);
// it then prints that commit, and the download and verify messages name it instead of HEAD. The tag pin
// still compares the tag with HEAD: a resume runs from the tag's ref, where the walk is empty.
#endregion

namespace DevCli.Commands;

internal sealed class ReleasePipeline
{
  private readonly PipelineConsole OutputPipelineConsole;
  private readonly ITerminal Terminal;
  private readonly CheckVersionCommand.Handler CheckVersionHandler;
  private readonly IPackableProjectService PackableProjectService;
  private string CurrentStep = "Release setup";

  public ReleasePipeline
  (
    PipelineConsole pipelineConsole,
    CheckVersionCommand.Handler checkVersionHandler,
    IPackableProjectService packableProjectService
  )
  {
    OutputPipelineConsole = pipelineConsole;
    Terminal = pipelineConsole.Terminal;
    CheckVersionHandler = checkVersionHandler;
    PackableProjectService = packableProjectService;
  }

  public async Task<PipelineResult> RunAsync(string repoRoot, string? apiKey, CancellationToken cancellationToken)
  {
    Terminal.WriteLine("Pipeline: tag-gate → check-version → locate-run → download-artifact → verify → push\n");

    try
    {
      return await RunStepsAsync(repoRoot, apiKey, cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      return OutputPipelineConsole.Abort($"{CurrentStep} cancelled");
    }
    catch (Exception exception)
    {
      Terminal.WriteErrorLine($"{CurrentStep} failed: {exception.Message}");
      return OutputPipelineConsole.Abort($"{CurrentStep} failed");
    }
  }

  private void BeginStep(int number, string name)
  {
    CurrentStep = name;
    OutputPipelineConsole.Banner($"Step {number}/6: {name}");
  }

  private async Task<PipelineResult> RunStepsAsync(string repoRoot, string? apiKey, CancellationToken cancellationToken)
  {
    string? version = await new RepoVersionService(Terminal, repoRoot).AssertVersionSsot(cancellationToken);
    if (version is null)
    {
      return OutputPipelineConsole.Abort("Assert Version SSOT failed");
    }

    BeginStep(1, "Release Gate — Tag Assertions");
    PipelineResult? pipelineResult = await RunTagGateAsync(version, cancellationToken);
    if (pipelineResult is not null)
    {
      return pipelineResult;
    }

    BeginStep(2, "Check Version");
    StepOutcome stepOutcome = await OutputPipelineConsole.RunStepAsync("Check Version", () => CheckVersionHandler.Handle(new CheckVersionCommand(), cancellationToken).AsTask(), cancellationToken);
    PipelineResult? checkVersionFailurePipelineResult = CheckVersionFailure(stepOutcome);
    if (checkVersionFailurePipelineResult is not null)
    {
      return checkVersionFailurePipelineResult;
    }

    CurrentStep = "Packable Set";
    IReadOnlyList<PackableProject> packableProjects = await PackableProjectService.GetPackableProjectsAsync(repoRoot, cancellationToken);
    if (packableProjects.Count == 0)
    {
      Terminal.WriteErrorLine("Release gate failed: no packable projects found under source/.");
      return OutputPipelineConsole.Abort("no packable projects found");
    }

    Terminal.WriteLine($"Packable set ({packableProjects.Count}): {string.Join(", ", packableProjects.Select(packableProject => packableProject.PackageId))}");

    BeginStep(3, "Locate CI Run");
    LocateRunOutcome locateRunOutcome = await CiArtifactService.LocateCiRunAsync(cancellationToken);
    PipelineResult? locateFailurePipelineResult = LocateFailure(locateRunOutcome);
    if (locateFailurePipelineResult is not null)
    {
      return locateFailurePipelineResult;
    }

    if (locateRunOutcome.SkippedCommitCount > 0)
    {
      Terminal.WriteLine($"HEAD {ShortSha(locateRunOutcome.HeadSha)} is {locateRunOutcome.SkippedCommitCount} kanban-only commit(s) past {ShortSha(locateRunOutcome.TargetSha)}; promoting the artifact built at {locateRunOutcome.TargetSha}.");
    }

    Terminal.WriteLine($"Found {locateRunOutcome.CandidateRuns.Count} candidate CI run(s) for commit {ShortSha(locateRunOutcome.TargetSha)}.");

    BeginStep(4, "Download Artifact");
    DownloadArtifactOutcome downloadArtifactOutcome = await new CiArtifactService(Terminal)
      .DownloadPackagesArtifactAsync(repoRoot, locateRunOutcome.CandidateRuns, cancellationToken);
    if (downloadArtifactOutcome.DownloadArtifactStatus == DownloadArtifactStatus.Exhausted)
    {
      return DownloadFailure(downloadArtifactOutcome, locateRunOutcome);
    }

    Terminal.WriteLine($"Downloaded '{downloadArtifactOutcome.ArtifactName}' from run {downloadArtifactOutcome.CiRunSummary!.DatabaseId} ({downloadArtifactOutcome.CiRunSummary.Event}).");

    BeginStep(5, "Verify Package Set");
    PipelineResult? verifyFailurePipelineResult = VerifyPackageSet(repoRoot, packableProjects, version, locateRunOutcome.TargetSha);
    if (verifyFailurePipelineResult is not null)
    {
      return verifyFailurePipelineResult;
    }

    BeginStep(6, "Push to NuGet");
    await new NuGetPushService(Terminal).PushPackagesAsync(repoRoot, packableProjects, version, apiKey, cancellationToken);

    OutputPipelineConsole.Banner("Pipeline SUCCEEDED - Packages published to NuGet.org");
    return PipelineResult.SuccessPipelineResult;
  }

  private async Task<PipelineResult?> RunTagGateAsync(string version, CancellationToken cancellationToken)
  {
    if (Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME") == "release")
    {
      TagAssertionResult tagAssertionResult = TagAssertion.Validate(Environment.GetEnvironmentVariable("GITHUB_REF_NAME"), version);
      if (!tagAssertionResult.IsValid)
      {
        Terminal.WriteErrorLine($"Release gate failed: {tagAssertionResult.Error}");
        return OutputPipelineConsole.Abort("release tag does not match source version");
      }

      Terminal.WriteLine($"Tag assertion passed: {tagAssertionResult.ExpectedTag}");
    }
    else
    {
      Terminal.WriteLine("Tag assertion skipped: GITHUB_EVENT_NAME is not 'release' (break-glass/local release has no triggering ref tag to assert against; the tag-pin check below still applies).");
    }

    TagPinOutcome tagPinOutcome = await ReleaseGitGate.CheckTagPinAsync(version, cancellationToken);
    string pinTag = $"v{version}";
    switch (tagPinOutcome.TagPinStatus)
    {
      case TagPinStatus.NoTag:
        Terminal.WriteLine($"Tag pin: {pinTag} not yet tagged.");
        break;
      case TagPinStatus.Match:
        Terminal.WriteLine($"Tag pin passed: HEAD is at {pinTag}.");
        break;
      case TagPinStatus.Mismatch:
        Terminal.WriteErrorLine($"Release gate failed: tag {pinTag} already exists at commit {ShortSha(tagPinOutcome.TagCommit)}; this run is at {ShortSha(tagPinOutcome.HeadCommit)}. A partial-publish resume must run from the tag's commit (or bump the version if source changed).");
        return OutputPipelineConsole.Abort("tag pin mismatch");
      case TagPinStatus.GitError:
        Terminal.WriteErrorLine($"Release gate failed: tag pin check could not run — {tagPinOutcome.Detail}");
        return OutputPipelineConsole.Abort("tag pin check could not run");
      default:
        return OutputPipelineConsole.AbortUnhandled("tag pin", tagPinOutcome.TagPinStatus);
    }

    AncestorCheckOutcome ancestorCheckOutcome = await new ReleaseGitGate(Terminal).CheckHeadAncestorOfMasterAsync(cancellationToken);
    switch (ancestorCheckOutcome.AncestorCheckStatus)
    {
      case AncestorCheckStatus.Ancestor:
        return null;
      case AncestorCheckStatus.NotAncestor:
        Terminal.WriteErrorLine("Release gate failed: current commit is not an ancestor of master. Releases must be cut from commits on master.");
        return OutputPipelineConsole.Abort("commit not on master");
      case AncestorCheckStatus.MasterUnresolvable:
        Terminal.WriteErrorLine("Release gate failed: cannot resolve origin/master or master — ensure the checkout has full history (fetch-depth: 0) and a master ref exists.");
        return OutputPipelineConsole.Abort("master ref unresolvable");
      case AncestorCheckStatus.GitError:
        Terminal.WriteErrorLine($"Release gate failed: ancestor check could not run — {ancestorCheckOutcome.Detail}");
        return OutputPipelineConsole.Abort("ancestor check could not run");
      default:
        return OutputPipelineConsole.AbortUnhandled("ancestor check", ancestorCheckOutcome.AncestorCheckStatus);
    }
  }

  private PipelineResult? CheckVersionFailure(StepOutcome stepOutcome)
  {
    switch (stepOutcome)
    {
      case StepOutcome.Succeeded:
        return null;
      case StepOutcome.Failed:
        return OutputPipelineConsole.Abort(CheckVersionAbort.FormatAbortReason(CheckVersionHandler.LastCheckVersionOutcome, CheckVersionHandler.GitHubPackageFeedUnreadableException));
      case StepOutcome.Cancelled:
        return OutputPipelineConsole.Abort("Check Version cancelled");
      case StepOutcome.Threw:
        return OutputPipelineConsole.Abort("Check Version threw");
      default:
        return OutputPipelineConsole.AbortUnhandled("check-version step", stepOutcome);
    }
  }

  private PipelineResult? LocateFailure(LocateRunOutcome locateRunOutcome)
  {
    switch (locateRunOutcome.LocateRunStatus)
    {
      case LocateRunStatus.Found:
        return null;
      case LocateRunStatus.GhUnavailable:
        Terminal.WriteErrorLine("Release gate failed: release mode promotes CI-built artifacts and requires the gh CLI. On runners GH_TOKEN is provided by workflow.yml; locally install gh and run 'gh auth login'.");
        return OutputPipelineConsole.Abort("gh CLI unavailable");
      case LocateRunStatus.GhFailed:
        Terminal.WriteErrorLine($"Release gate failed: gh run list failed — {locateRunOutcome.Detail}. If this is transient (network/rate limit), retry; for auth issues run 'gh auth login'.");
        return OutputPipelineConsole.Abort("gh run list failed");
      case LocateRunStatus.NoMatchingRun:
        string walkDetail = locateRunOutcome.Detail is null ? "" : $" {locateRunOutcome.Detail}";
        Terminal.WriteErrorLine($"Release gate failed: no successful CI run of workflow.yml exists for commit {locateRunOutcome.HeadSha}, or for a commit it is only kanban-only commits past.{walkDetail} Only tested CI artifacts are published — this commit must pass CI first. If a run failed, fix and re-run it (gh run rerun <run-id>). If no run started, run CI/CD Pipeline manually on master (gh workflow run workflow.yml --ref master -f mode=merge) and release from the tested commit.");
        return OutputPipelineConsole.Abort("no successful CI run found");
      default:
        return OutputPipelineConsole.AbortUnhandled("locate-run", locateRunOutcome.LocateRunStatus);
    }
  }

  private PipelineResult DownloadFailure(DownloadArtifactOutcome downloadArtifactOutcome, LocateRunOutcome locateRunOutcome)
  {
    if (downloadArtifactOutcome.ExpiredEncounters.Count > 0)
    {
      string expiredDetail = string.Join("; ", downloadArtifactOutcome.ExpiredEncounters.Select(expiredArtifactEncounter => $"run {expiredArtifactEncounter.RunId} ({expiredArtifactEncounter.Event}): {string.Join(", ", expiredArtifactEncounter.ArtifactNames)}"));
      Terminal.WriteErrorLine($"Release gate failed: every candidate CI run's Packages-* artifact has expired — {expiredDetail}. Re-run CI to produce a fresh tested artifact (gh run rerun {downloadArtifactOutcome.ExpiredEncounters[0].RunId}).");
    }
    else
    {
      Terminal.WriteErrorLine($"Release gate failed: no candidate CI run for commit {locateRunOutcome.TargetSha} uploaded a Packages-* artifact. Re-run CI to produce one (gh run rerun {locateRunOutcome.CandidateRuns[0].DatabaseId}).");
    }

    return OutputPipelineConsole.Abort("no usable CI artifact found");
  }

  private PipelineResult? VerifyPackageSet(string repoRoot, IReadOnlyList<PackableProject> packableProjects, string version, string artifactSha)
  {
    string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
    string[] actualNupkgPaths = Directory.Exists(artifactsDir) ? Directory.GetFiles(artifactsDir, "*.nupkg") : [];
    IReadOnlyList<string> actualFileNames = [.. actualNupkgPaths.Select(Path.GetFileName).OfType<string>()];

    PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actualFileNames, packableProjects, version);
    if (packageSetVerification.IsMatch)
    {
      Terminal.WriteLine("Package set verified.");
      return null;
    }

    if (packageSetVerification.Missing.Count > 0)
    {
      Terminal.WriteErrorLine($"Release gate failed: downloaded artifact is missing package(s): {string.Join(", ", packageSetVerification.Missing)}.");
    }

    if (packageSetVerification.Unexpected.Count > 0)
    {
      Terminal.WriteErrorLine($"Release gate failed: downloaded artifact has unexpected package(s): {string.Join(", ", packageSetVerification.Unexpected)}.");
    }

    Terminal.WriteErrorLine($"CI run likely predates the version bump — re-run CI on commit {artifactSha} and retry.");
    return OutputPipelineConsole.Abort("downloaded package set does not match derived packable set");
  }

  private static string ShortSha(string? sha) =>
    string.IsNullOrEmpty(sha) ? "(unknown)" : sha.Length > 7 ? sha[..7] : sha;
}
