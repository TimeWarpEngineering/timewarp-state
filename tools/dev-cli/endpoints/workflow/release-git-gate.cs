#region Purpose
// Git checks that gate a release: the version tag pin and the "HEAD is on master" ancestor check.
#endregion

#region Design
// Every git call uses WithNoValidation and reads the exit code; failures come back as outcome statuses,
// never as exceptions, so ReleasePipeline owns the operator-facing message. The token reaches every call.
#endregion

namespace DevCli.Commands;

internal enum TagPinStatus
{
  NoTag,
  Match,
  Mismatch,
  GitError
}

internal sealed record TagPinOutcome(TagPinStatus TagPinStatus, string? TagCommit, string? HeadCommit, string? Detail);

internal enum AncestorCheckStatus
{
  Ancestor,
  NotAncestor,
  MasterUnresolvable,
  GitError
}

internal sealed record AncestorCheckOutcome(AncestorCheckStatus AncestorCheckStatus, string? Detail);

internal sealed class ReleaseGitGate
{
  private readonly ITerminal Terminal;

  public ReleaseGitGate(ITerminal terminal)
  {
    Terminal = terminal;
  }

  public static async Task<TagPinOutcome> CheckTagPinAsync(string version, CancellationToken cancellationToken)
  {
    string tag = $"v{version}";

    CommandOutput commandOutput = await GitAsync(cancellationToken, "rev-parse", "-q", "--verify", $"refs/tags/{tag}");

    if (commandOutput.ExitCode != 0)
    {
      return string.IsNullOrWhiteSpace(commandOutput.Stderr)
        ? new TagPinOutcome(TagPinStatus.NoTag, null, null, null)
        : new TagPinOutcome(TagPinStatus.GitError, null, null, commandOutput.Stderr.Trim());
    }

    CommandOutput tagCommitResultCommandOutput = await GitAsync(cancellationToken, "rev-parse", $"{tag}^{{commit}}");

    if (tagCommitResultCommandOutput.ExitCode != 0)
    {
      return new TagPinOutcome(TagPinStatus.GitError, null, null, tagCommitResultCommandOutput.Stderr.Trim());
    }

    CommandOutput headResultCommandOutput = await GitAsync(cancellationToken, "rev-parse", "HEAD");

    if (headResultCommandOutput.ExitCode != 0)
    {
      return new TagPinOutcome(TagPinStatus.GitError, null, null, headResultCommandOutput.Stderr.Trim());
    }

    string tagCommit = tagCommitResultCommandOutput.Stdout.Trim();
    string headCommit = headResultCommandOutput.Stdout.Trim();

    TagPinStatus tagPinStatus = string.Equals(tagCommit, headCommit, StringComparison.Ordinal)
      ? TagPinStatus.Match
      : TagPinStatus.Mismatch;
    return new TagPinOutcome(tagPinStatus, tagCommit, headCommit, null);
  }

  public async Task<AncestorCheckOutcome> CheckHeadAncestorOfMasterAsync(CancellationToken cancellationToken)
  {
    string masterRef = "origin/master";

    CommandOutput commandOutput = await GitAsync(cancellationToken, "rev-parse", "--verify", masterRef);

    if (commandOutput.ExitCode != 0)
    {
      masterRef = "master";

      CommandOutput fallbackVerifyResultCommandOutput = await GitAsync(cancellationToken, "rev-parse", "--verify", masterRef);

      if (fallbackVerifyResultCommandOutput.ExitCode != 0)
      {
        return new AncestorCheckOutcome(AncestorCheckStatus.MasterUnresolvable, null);
      }

      Terminal.WriteLine("origin/master not found; using local master.");
    }

    CommandOutput ancestorResultCommandOutput = await GitAsync(cancellationToken, "merge-base", "--is-ancestor", "HEAD", masterRef);

    return ancestorResultCommandOutput.ExitCode switch
    {
      0 => new AncestorCheckOutcome(AncestorCheckStatus.Ancestor, null),
      1 => new AncestorCheckOutcome(AncestorCheckStatus.NotAncestor, null),
      _ => new AncestorCheckOutcome(AncestorCheckStatus.GitError, ancestorResultCommandOutput.Stderr.Trim())
    };
  }

  internal static Task<CommandOutput> GitAsync(CancellationToken cancellationToken, params string[] arguments) =>
    Shell.Builder("git")
      .WithArguments(arguments)
      .WithNoValidation()
      .CaptureAsync(cancellationToken);
}
