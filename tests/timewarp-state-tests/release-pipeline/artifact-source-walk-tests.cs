#region Purpose
// Proves the release locate-run walk promotes the green commit behind kanban-only commits and refuses
// when a commit in between changes a shipping path (task 133).
#endregion

#region Design
// ArtifactSourceWalk is the same type `dev workflow` (release mode) runs. FakeCommitCiLookup stands in
// for gh and git: a fake run list per commit and fake changed paths per commit. It records which
// commits were asked for runs, so a test can prove a green HEAD costs one lookup and that the walk stops.
// The history mirrors 2026-10-31: merge commit d120f3a with a green push run, then a land-kanban
// commit e05df14 with no run.
#endregion

namespace ArtifactSourceWalkTests;

public class Should_
{
  private const string LandKanbanSha = "e05df14500000000000000000000000000000000";
  private const string SecondLandKanbanSha = "f00dfeed00000000000000000000000000000000";
  private const string MergeSha = "d120f3a000000000000000000000000000000000";
  private const string OlderMergeSha = "a1b2c3d400000000000000000000000000000000";

  public async Task Return_Head_When_Head_Has_A_Successful_Run()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Runs[MergeSha] = [Run(101, "push", MergeSha)];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(MergeSha, [MergeSha, OlderMergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.Ok.ShouldBeTrue();
    artifactSourceWalkResult.ReleaseTargetVerdict.TargetSha.ShouldBe(MergeSha);
    artifactSourceWalkResult.ReleaseTargetVerdict.SkippedCommitCount.ShouldBe(0);
    artifactSourceWalkResult.CandidateRuns.Select(ciRunSummary => ciRunSummary.DatabaseId).ShouldBe([101L]);
    fakeCommitCiLookup.RunQueries.ShouldBe([MergeSha]);
    fakeCommitCiLookup.PathQueries.ShouldBeEmpty();
  }

  public async Task Promote_The_Merge_Run_When_Head_Is_A_Land_Kanban_Commit()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Paths[LandKanbanSha] = ["kanban/done/132-update-nuget-packages/task.md", "kanban/in-progress/132-update-nuget-packages/task.md"];
    fakeCommitCiLookup.Runs[MergeSha] = [Run(201, "push", MergeSha)];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(LandKanbanSha, [LandKanbanSha, MergeSha, OlderMergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.Ok.ShouldBeTrue();
    artifactSourceWalkResult.ReleaseTargetVerdict.TargetSha.ShouldBe(MergeSha);
    artifactSourceWalkResult.ReleaseTargetVerdict.RunId.ShouldBe(201L);
    artifactSourceWalkResult.ReleaseTargetVerdict.SkippedCommitCount.ShouldBe(1);
    artifactSourceWalkResult.CandidateRuns.Select(ciRunSummary => ciRunSummary.DatabaseId).ShouldBe([201L]);
    artifactSourceWalkResult.ShippingCommitSha.ShouldBeNull();
    fakeCommitCiLookup.RunQueries.ShouldBe([LandKanbanSha, MergeSha]);
  }

  public async Task Skip_Several_Kanban_Only_Commits_And_An_Empty_Commit()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Paths[SecondLandKanbanSha] = [];
    fakeCommitCiLookup.Paths[LandKanbanSha] = ["kanban/done/132-update-nuget-packages/task.md"];
    fakeCommitCiLookup.Runs[MergeSha] = [Run(301, "push", MergeSha)];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(SecondLandKanbanSha, [SecondLandKanbanSha, LandKanbanSha, MergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.Ok.ShouldBeTrue();
    artifactSourceWalkResult.ReleaseTargetVerdict.TargetSha.ShouldBe(MergeSha);
    artifactSourceWalkResult.ReleaseTargetVerdict.SkippedCommitCount.ShouldBe(2);
  }

  public async Task Order_Push_Runs_First_And_Drop_Pull_Request_Runs_And_Other_Commits()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Paths[LandKanbanSha] = ["kanban/done/132-update-nuget-packages/task.md"];
    fakeCommitCiLookup.Runs[MergeSha] =
    [
      Run(401, "workflow_dispatch", MergeSha),
      Run(402, "pull_request", MergeSha),
      Run(403, "push", MergeSha),
      Run(404, "push", OlderMergeSha),
    ];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(LandKanbanSha, [LandKanbanSha, MergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.RunId.ShouldBe(403L);
    artifactSourceWalkResult.CandidateRuns.Select(ciRunSummary => ciRunSummary.DatabaseId).ShouldBe([403L, 401L]);
  }

  public async Task Refuse_When_A_Commit_After_The_Green_Run_Changes_A_Shipping_Path()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Paths[LandKanbanSha] = ["kanban/done/132-update-nuget-packages/task.md"];
    fakeCommitCiLookup.Paths[MergeSha] = ["kanban/done/132-update-nuget-packages/task.md", "source/timewarp-state/store.cs"];
    fakeCommitCiLookup.Runs[OlderMergeSha] = [Run(501, "push", OlderMergeSha)];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(LandKanbanSha, [LandKanbanSha, MergeSha, OlderMergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.Ok.ShouldBeFalse();
    artifactSourceWalkResult.CandidateRuns.ShouldBeEmpty();
    artifactSourceWalkResult.ShippingCommitSha.ShouldBe(MergeSha);
    artifactSourceWalkResult.ShippingPath.ShouldBe("source/timewarp-state/store.cs");
    fakeCommitCiLookup.RunQueries.ShouldBe([LandKanbanSha, MergeSha]);
  }

  public async Task Refuse_When_A_Rename_Moves_A_Shipping_File_Into_Kanban()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Paths[LandKanbanSha] = ["kanban/notes/store.cs", "source/timewarp-state/store.cs"];
    fakeCommitCiLookup.Runs[MergeSha] = [Run(601, "push", MergeSha)];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(LandKanbanSha, [LandKanbanSha, MergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.Ok.ShouldBeFalse();
    artifactSourceWalkResult.ShippingPath.ShouldBe("source/timewarp-state/store.cs");
  }

  public async Task Refuse_When_The_Walk_Runs_Out_Of_Commits()
  {
    FakeCommitCiLookup fakeCommitCiLookup = new();
    fakeCommitCiLookup.Paths[LandKanbanSha] = ["kanban/done/132-update-nuget-packages/task.md"];
    fakeCommitCiLookup.Paths[MergeSha] = ["kanban/done/131-something/task.md"];

    ArtifactSourceWalkResult artifactSourceWalkResult = await ArtifactSourceWalk.RunAsync(LandKanbanSha, [LandKanbanSha, MergeSha], fakeCommitCiLookup, CancellationToken.None);

    artifactSourceWalkResult.ReleaseTargetVerdict.Ok.ShouldBeFalse();
    artifactSourceWalkResult.ReleaseTargetVerdict.Reason.ShouldNotBeNull().ShouldContain(LandKanbanSha);
    artifactSourceWalkResult.ShippingCommitSha.ShouldBeNull();
  }

  private static CiRunSummary Run(long id, string eventName, string headSha) =>
    new() { DatabaseId = id, Event = eventName, HeadSha = headSha, CreatedAt = $"2026-10-31T00:00:{id % 60:00}Z" };

  private sealed class FakeCommitCiLookup : ICommitCiLookup
  {
    public Dictionary<string, IReadOnlyList<CiRunSummary>> Runs { get; } = [];

    public Dictionary<string, IReadOnlyList<string>> Paths { get; } = [];

    public List<string> RunQueries { get; } = [];

    public List<string> PathQueries { get; } = [];

    public Task<IReadOnlyList<CiRunSummary>> GetSuccessfulRunsAsync(string sha, CancellationToken ct)
    {
      RunQueries.Add(sha);
      return Task.FromResult(Runs.TryGetValue(sha, out IReadOnlyList<CiRunSummary>? runs) ? runs : []);
    }

    public Task<IReadOnlyList<string>> GetChangedPathsAsync(string sha, CancellationToken ct)
    {
      PathQueries.Add(sha);
      return Task.FromResult(Paths.TryGetValue(sha, out IReadOnlyList<string>? paths)
        ? paths
        : throw new InvalidOperationException($"No fake paths for {sha}."));
    }
  }
}
