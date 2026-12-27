#region Purpose
// Verify when sealed objects and their immutable collections retain identity across a clone.
#endregion

#region Design
// The leaf is also a clone root. The inherited counter and recursive link must keep independent copies.
#endregion

namespace GeneratedCloneShapeTests;

public partial class Should_
{
  [GenerateClone, NotTest]
  public sealed record Snapshot(string Name);

  [NotTest]
  public abstract class CounterBase
  {
    private int Count;
    public int Increment() => ++Count;
  }

  [NotTest]
  public sealed class DerivedCounter : CounterBase;

  [NotTest]
  public sealed class RecursiveLink
  {
    public RecursiveLink NextRecursiveLink { get; }

    public RecursiveLink() => NextRecursiveLink = this;
  }

  [GenerateClone, NotTest]
  public sealed class SnapshotHolder
  {
    public ImmutableList<Snapshot> Snapshots { get; set; } = [];
    public DerivedCounter DerivedCounter { get; } = new();
    public RecursiveLink RecursiveLink { get; } = new();
  }

  public void Share_Immutable_Leaves_But_Clone_Hidden_State_And_Recursive_Links()
  {
    Snapshot snapshot = new("main");
    SnapshotHolder originalSnapshotHolder = new() { Snapshots = [snapshot] };
    originalSnapshotHolder.DerivedCounter.Increment().ShouldBe(1);

    SnapshotHolder cloneSnapshotHolder = originalSnapshotHolder.Clone()!;

    snapshot.Clone().ShouldBeSameAs(snapshot);
    cloneSnapshotHolder.Snapshots.ShouldBeSameAs(originalSnapshotHolder.Snapshots);
    cloneSnapshotHolder.DerivedCounter.Increment().ShouldBe(2);
    originalSnapshotHolder.DerivedCounter.Increment().ShouldBe(2);
    cloneSnapshotHolder.RecursiveLink.ShouldNotBeSameAs(originalSnapshotHolder.RecursiveLink);
    cloneSnapshotHolder.RecursiveLink.NextRecursiveLink.ShouldBeSameAs(cloneSnapshotHolder.RecursiveLink);
  }
}
