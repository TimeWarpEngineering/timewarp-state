#region Purpose
// Finds the successful CI run to promote (HEAD's, or that of the green commit HEAD is only kanban-only
// commits past) and downloads its Packages-* artifact into artifacts/packages.
#endregion

#region Design
// Release promotes tested CI output (Nuru 458 / Ganda 209), so it never rebuilds. gh calls use
// WithNoValidation and read the exit code; a missing gh binary surfaces as Win32Exception -> GhUnavailable.
// Unrecoverable gh failures throw InvalidOperationException; ReleasePipeline turns that into an abort.
// Locate-run walks first-parent history through ArtifactSourceWalk (task 133); GhGitCommitCiLookup is
// its gh/git side. A failed gh run list throws GhRunListException so the walk ends and locate-run
// reports GhFailed, as it did before the walk existed.

// Locate-run result. TargetSha is the commit whose artifact is promoted: HEAD, or the
// green commit HEAD is SkippedCommitCount kanban-only commits past. On failure it is HEAD.
// Thrown by GhGitCommitCiLookup when gh run list exits non-zero.
// --no-renames lists both sides of a rename, so a move from source/ into kanban/ still shows source/.
#endregion

namespace DevCli.Commands;

internal enum LocateRunStatus
{
  Found,
  GhUnavailable,
  GhFailed,
  NoMatchingRun
}

internal sealed record LocateRunOutcome
(
  LocateRunStatus locateRunStatus,
  string HeadSha,
  string TargetSha,
  int SkippedCommitCount,
  IReadOnlyList<CiRunSummary> CandidateRuns,
  string? Detail
)
{
  public static LocateRunOutcome Failed(LocateRunStatus locateRunStatus, string headSha, string? detail) =>
    new(locateRunStatus, headSha, headSha, 0, [], detail);
}

internal enum DownloadArtifactStatus
{
  Downloaded,
  Exhausted
}

internal sealed record DownloadArtifactOutcome(DownloadArtifactStatus downloadArtifactStatus, CiRunSummary? ciRunSummary, string? ArtifactName, IReadOnlyList<ExpiredArtifactEncounter> ExpiredEncounters);

internal sealed record ExpiredArtifactEncounter(long RunId, string Event, IReadOnlyList<string> ArtifactNames);

internal sealed class CiArtifactService
{
  private readonly ITerminal Terminal;

  public CiArtifactService(ITerminal terminal)
  {
    Terminal = terminal;
  }

  public static async Task<LocateRunOutcome> LocateCiRunAsync(CancellationToken cancellationToken)
  {
    CommandOutput commandOutput = await ReleaseGitGate.GitAsync(cancellationToken, "rev-parse", "HEAD");

    if (commandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException($"Could not determine HEAD commit: {commandOutput.Stderr.Trim()}");
    }

    string headSha = commandOutput.Stdout.Trim();

    CommandOutput revListResultCommandOutput = await ReleaseGitGate.GitAsync(cancellationToken, "rev-list", "--first-parent", $"--max-count={ReleaseGuard.ReleaseTargetWalkLimit}", headSha);

    if (revListResultCommandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException($"Could not list first-parent history from HEAD: {revListResultCommandOutput.Stderr.Trim()}");
    }

    string[] firstParentShas = revListResultCommandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    ArtifactSourceWalkResult artifactSourceWalkResult;
    try
    {
      artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(headSha, firstParentShas, new GhGitCommitCiLookup(), cancellationToken);
    }
    catch (Win32Exception)
    {
      return LocateRunOutcome.Failed(LocateRunStatus.GhUnavailable, headSha, null);
    }
    catch (GhRunListException ghRunListException)
    {
      return LocateRunOutcome.Failed(LocateRunStatus.GhFailed, headSha, ghRunListException.Message);
    }

    if (!artifactSourceWalkResult.releaseTargetVerdict.Ok)
    {
      string? detail = artifactSourceWalkResult.ShippingCommitSha is null
        ? null
        : $"Commit {artifactSourceWalkResult.ShippingCommitSha} changes {artifactSourceWalkResult.ShippingPath}, outside {ReleaseGuard.NonShippingPathPrefix}, so no earlier green run can stand in for it.";
      return LocateRunOutcome.Failed(LocateRunStatus.NoMatchingRun, headSha, detail);
    }

    return new LocateRunOutcome(LocateRunStatus.Found, headSha, artifactSourceWalkResult.releaseTargetVerdict.TargetSha!, artifactSourceWalkResult.releaseTargetVerdict.SkippedCommitCount, artifactSourceWalkResult.CandidateRuns, null);
  }

  public async Task<DownloadArtifactOutcome> DownloadPackagesArtifactAsync(
    string repoRoot,
    IReadOnlyList<CiRunSummary> candidateRuns,
    CancellationToken cancellationToken)
  {
    string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
    List<ExpiredArtifactEncounter> expiredEncounters = [];

    foreach (CiRunSummary ciRunSummary in candidateRuns)
    {
      CommandOutput commandOutput = await Gh.Api($"repos/{{owner}}/{{repo}}/actions/runs/{ciRunSummary.DatabaseId}/artifacts")
        .WithNoValidation()
        .CaptureAsync(cancellationToken);

      if (commandOutput.ExitCode != 0)
      {
        throw new InvalidOperationException($"Failed to list artifacts for run {ciRunSummary.DatabaseId}: {commandOutput.Stderr.Trim()}");
      }

      RunArtifactListResponse? runArtifactListResponse = JsonSerializer.Deserialize(commandOutput.Stdout, DevCliJsonContext.Default.RunArtifactListResponse);
      PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact(runArtifactListResponse?.Artifacts ?? []);

      if (packagesArtifactOutcome.PackagesArtifactStatus == PackagesArtifactStatus.Expired)
      {
        expiredEncounters.Add(new ExpiredArtifactEncounter(ciRunSummary.DatabaseId, ciRunSummary.Event, packagesArtifactOutcome.ExpiredNames));
        continue;
      }

      if (packagesArtifactOutcome.PackagesArtifactStatus == PackagesArtifactStatus.NoneMatching)
      {
        continue;
      }

      RunArtifact runArtifact = packagesArtifactOutcome.RunArtifact!;

      if (Directory.Exists(artifactsDir))
      {
        Directory.Delete(artifactsDir, recursive: true);
      }

      Directory.CreateDirectory(artifactsDir);

      Terminal.WriteLine($"Downloading artifact '{runArtifact.Name}' from run {ciRunSummary.DatabaseId} ({ciRunSummary.Event})...");

      int exitCode = await Gh.Run()
        .Download(ciRunSummary.DatabaseId.ToString(CultureInfo.InvariantCulture))
        .WithName(runArtifact.Name)
        .WithDirectory(artifactsDir)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .RunAsync(cancellationToken);

      if (exitCode != 0)
      {
        throw new InvalidOperationException($"Failed to download artifact '{runArtifact.Name}' from run {ciRunSummary.DatabaseId} (gh exit {exitCode}).");
      }

      return new DownloadArtifactOutcome(DownloadArtifactStatus.Downloaded, ciRunSummary, runArtifact.Name, expiredEncounters);
    }

    return new DownloadArtifactOutcome(DownloadArtifactStatus.Exhausted, null, null, expiredEncounters);
  }
}

internal sealed class GhRunListException : Exception
{
  public GhRunListException(string message) : base(message) { }

  public GhRunListException() { }

  public GhRunListException(string message, Exception innerException) : base(message, innerException) { }
}

internal sealed class GhGitCommitCiLookup : ICommitCiLookup
{
  public async Task<IReadOnlyList<CiRunSummary>> GetSuccessfulRunsAsync(string sha, CancellationToken ct)
  {
    CommandOutput commandOutput = await Gh.Run()
      .List()
      .WithWorkflow("workflow.yml")
      .WithCommit(sha)
      .WithStatus("success")
      .WithJson("databaseId", "event", "headSha", "createdAt")
      .WithNoValidation()
      .CaptureAsync(ct);

    if (commandOutput.ExitCode != 0)
    {
      throw new GhRunListException(commandOutput.Stderr.Trim());
    }

    return JsonSerializer.Deserialize(commandOutput.Stdout, DevCliJsonContext.Default.ListCiRunSummary) ?? [];
  }

  public async Task<IReadOnlyList<string>> GetChangedPathsAsync(string sha, CancellationToken ct)
  {
    CommandOutput commandOutput = await ReleaseGitGate.GitAsync(ct, "diff", "--name-only", "--no-renames", $"{sha}^1", sha);

    if (commandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException($"Could not list the paths changed by {sha}: {commandOutput.Stderr.Trim()}");
    }

    return commandOutput.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
  }
}
