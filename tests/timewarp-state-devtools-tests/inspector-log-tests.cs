#region Purpose
// Proves InspectorLog keeps a bounded, ordered list and tells every circuit when it changes.
#endregion

#region Design
// The log is process-wide and written from request threads, so these tests hit it concurrently and
// check the cap, the sequences, and the Changed notifications for pause and clear.

// Enhanced navigation prerenders the next page into a new store; the circuit emits no new init.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class InspectorLog_Should
{
  public static void KeepUniqueSequencesAndTheCapUnderConcurrentAdds()
  {
    InspectorLog inspectorLog = new();
    Parallel.For(0, 1000, index => inspectorLog.Add(Entry("Action" + index)));

    IReadOnlyList<ActionLogEntry> snapshot = inspectorLog.Snapshot();
    snapshot.Count.ShouldBe(InspectorLog.MaxEntries);
    snapshot.Select(actionLogEntry => actionLogEntry.Sequence).Distinct().Count().ShouldBe(InspectorLog.MaxEntries);
    snapshot.Select(actionLogEntry => actionLogEntry.Sequence).Min().ShouldBeGreaterThan(0);
  }

  public static void TrimTheOldestEntriesPastTheCap()
  {
    InspectorLog inspectorLog = new();
    for (int index = 1; index <= InspectorLog.MaxEntries + 10; index++)
    {
      inspectorLog.Add(Entry("Action" + index));
    }

    IReadOnlyList<ActionLogEntry> snapshot = inspectorLog.Snapshot();
    snapshot.Count.ShouldBe(InspectorLog.MaxEntries);
    snapshot[0].ActionName.ShouldBe("Action11");
    snapshot[^1].ActionName.ShouldBe("Action" + (InspectorLog.MaxEntries + 10));
  }

  public static void FoldTheLatestSnapshotPerStateUpToASequence()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":0}""", "init"));
    inspectorLog.Add(Snap("OtherState", """{"name":"a"}""", "Set"));
    inspectorLog.Add(Snap("CounterState", """{"count":5}""", "Increment"));
    inspectorLog.Add(Entry("NoSnapshot"));

    IReadOnlyList<FoldedState> current = inspectorLog.FoldCurrent();
    current.Count.ShouldBe(2);
    current[0].StateTypeName.ShouldBe("CounterState");
    current[0].Json.ShouldBe("""{"count":5}""");
    current[1].StateTypeName.ShouldBe("OtherState");
    current[1].Json.ShouldBe("""{"name":"a"}""");

    long firstCounter = inspectorLog.Snapshot()[0].Sequence;
    IReadOnlyList<FoldedState> throughFirst = inspectorLog.FoldThrough(firstCounter);
    throughFirst.ShouldHaveSingleItem().Json.ShouldBe("""{"count":0}""");
    inspectorLog.TryGetPreviousSnapshot("CounterState", inspectorLog.Snapshot()[2].Sequence, out FoldedState? foldedState).ShouldBeTrue();
    foldedState.ShouldNotBeNull();
    foldedState.Json.ShouldBe("""{"count":0}""");
    inspectorLog.TryGetPreviousSnapshot("CounterState", firstCounter, out _).ShouldBeFalse();
  }

  public static void PreserveTruncationOnTheFoldedSnapshot()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":1}""", "Increment", truncated: true));
    FoldedState foldedState = inspectorLog.FoldCurrent().ShouldHaveSingleItem();
    foldedState.Truncated.ShouldBeTrue();
    foldedState.Json.ShouldBe("""{"count":1}""");
  }

  public static void KeepAnIdleStatesSnapshotAfterItsEntryIsTrimmed()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("IdleState", """{"n":1}""", "Init"));
    for (int index = 0; index < InspectorLog.MaxEntries + 5; index++)
    {
      inspectorLog.Add(Snap("BusyState", """{"n":2}""", "Tick" + index));
    }

    inspectorLog.FoldCurrent().Select(foldedState => foldedState.StateTypeName).ShouldBe(["BusyState", "IdleState"]);
  }

  public static void LeaveTheCurrentFoldUnchangedUntilPendingRowsFlush()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":1}""", "First"));
    inspectorLog.SetPaused(true);
    inspectorLog.Add(Snap("CounterState", """{"count":2}""", "Second"));
    inspectorLog.FoldCurrent().ShouldHaveSingleItem().Json.ShouldBe("""{"count":1}""");
    inspectorLog.SetPaused(false);
    inspectorLog.FoldCurrent().ShouldHaveSingleItem().Json.ShouldBe("""{"count":2}""");
  }

  public static void RaiseChangedWhenPausedOrClearedSoOtherCircuitsRefresh()
  {
    InspectorLog inspectorLog = new();
    int changes = 0;
    inspectorLog.Changed += () => Interlocked.Increment(ref changes);

    inspectorLog.SetPaused(true);
    changes.ShouldBe(1);
    inspectorLog.IsPaused.ShouldBeTrue();

    inspectorLog.SetPaused(true);
    changes.ShouldBe(1);

    inspectorLog.Add(Entry("Parked"));
    inspectorLog.SetPaused(false);
    changes.ShouldBe(2);

    inspectorLog.Clear(raiseChanged: true);
    changes.ShouldBe(3);
    inspectorLog.Snapshot().ShouldBeEmpty();
  }

  public static void KeepEachStoresFoldWhenTwoStoresInterleave()
  {
    const string prerenderStoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const string interactiveStoreId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":0}""", "init", storeId: prerenderStoreId, render: InspectorCapture.PrerenderRender));
    inspectorLog.Add(Snap("CounterState", """{"count":0}""", "init", storeId: interactiveStoreId, render: InspectorCapture.InteractiveRender));
    inspectorLog.Add(Snap("CounterState", """{"count":5}""", "Increment", storeId: interactiveStoreId, render: InspectorCapture.InteractiveRender));
    inspectorLog.Add(Snap("OtherState", """{"name":"a"}""", "Set", storeId: prerenderStoreId, render: InspectorCapture.PrerenderRender));

    IReadOnlyList<StoreSummary> stores = inspectorLog.ListStores();
    stores.Count.ShouldBe(2);
    stores[0].StoreId.ShouldBe(interactiveStoreId);
    stores[0].Render.ShouldBe(InspectorCapture.InteractiveRender);
    stores[1].StoreId.ShouldBe(prerenderStoreId);

    FoldedState foldedState = inspectorLog.FoldCurrent().ShouldHaveSingleItem();
    foldedState.StateTypeName.ShouldBe("CounterState");
    foldedState.Json.ShouldBe("""{"count":5}""");
    foldedState.StoreId.ShouldBe(interactiveStoreId);

    IReadOnlyList<FoldedState> prerenderFold = inspectorLog.FoldStore(prerenderStoreId);
    prerenderFold.Count.ShouldBe(2);
    prerenderFold.Single(foldedState => foldedState.StateTypeName == "CounterState").Json.ShouldBe("""{"count":0}""");
    prerenderFold.Single(foldedState => foldedState.StateTypeName == "OtherState").Json.ShouldBe("""{"name":"a"}""");

    long increment = inspectorLog.Snapshot().Single(actionLogEntry => actionLogEntry.ActionName == "Increment").Sequence;
    inspectorLog.TryGetPreviousSnapshot("CounterState", increment, out FoldedState? previousFoldedState).ShouldBeTrue();
    previousFoldedState.ShouldNotBeNull();
    previousFoldedState.StoreId.ShouldBe(interactiveStoreId);
    previousFoldedState.Json.ShouldBe("""{"count":0}""");
  }

  public static void KeepTheLiveStoreCurrentWhenALaterPrerenderStoreArrives()
  {
    const string interactiveStoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const string prerenderStoreId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":0}""", "init", storeId: interactiveStoreId, render: InspectorCapture.InteractiveRender));
    inspectorLog.Add(Snap("CounterState", """{"count":5}""", "Increment", storeId: interactiveStoreId, render: InspectorCapture.InteractiveRender));
    inspectorLog.Add(Snap("CounterState", """{"count":0}""", "init", storeId: prerenderStoreId, render: InspectorCapture.PrerenderRender));

    inspectorLog.ListStores()[0].StoreId.ShouldBe(prerenderStoreId);
    StoreSelection.Default(inspectorLog.ListStores())!.StoreId.ShouldBe(interactiveStoreId);
    FoldedState foldedState = inspectorLog.FoldCurrent().ShouldHaveSingleItem();
    foldedState.StoreId.ShouldBe(interactiveStoreId);
    foldedState.Json.ShouldBe("""{"count":5}""");
  }

  public static void FallBackToTheNewestStoreWhenEveryStoreIsAPrerender()
  {
    const string olderStoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const string newerStoreId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":1}""", "init", storeId: olderStoreId, render: InspectorCapture.PrerenderRender));
    inspectorLog.Add(Snap("CounterState", """{"count":2}""", "init", storeId: newerStoreId, render: InspectorCapture.PrerenderRender));

    inspectorLog.FoldCurrent().ShouldHaveSingleItem().StoreId.ShouldBe(newerStoreId);
  }

  public static void FoldThroughOnlyTheSelectedRowsStoreWhenStoresInterleave()
  {
    const string storeA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const string storeB = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Snap("CounterState", """{"count":1}""", "A1", storeId: storeA));
    inspectorLog.Add(Snap("CounterState", """{"count":100}""", "B1", storeId: storeB));
    inspectorLog.Add(Snap("OtherState", """{"name":"b"}""", "B2", storeId: storeB));
    inspectorLog.Add(Snap("CounterState", """{"count":2}""", "A2", storeId: storeA));
    inspectorLog.Add(Snap("CounterState", """{"count":200}""", "B3", storeId: storeB));

    long a2 = inspectorLog.Snapshot().Single(actionLogEntry => actionLogEntry.ActionName == "A2").Sequence;
    FoldedState foldedState = inspectorLog.FoldThrough(a2).ShouldHaveSingleItem();
    foldedState.StoreId.ShouldBe(storeA);
    foldedState.Json.ShouldBe("""{"count":2}""");

    long b2 = inspectorLog.Snapshot().Single(actionLogEntry => actionLogEntry.ActionName == "B2").Sequence;
    IReadOnlyList<FoldedState> throughB2 = inspectorLog.FoldThrough(b2);
    throughB2.Select(foldedState => foldedState.StateTypeName).ShouldBe(["CounterState", "OtherState"]);
    throughB2.ShouldAllBe(foldedState => foldedState.StoreId == storeB);
    throughB2[0].Json.ShouldBe("""{"count":100}""");
  }

  private static ActionLogEntry Snap
  (
    string stateTypeName,
    string json,
    string actionName,
    bool truncated = false,
    string storeId = "",
    string render = ""
  ) =>
    new()
    {
      Name = stateTypeName + "." + actionName,
      ActionName = actionName,
      StateTypeName = stateTypeName,
      Status = "Ok",
      Sequence = 0,
      DurationMilliseconds = 1,
      StartTimeUtc = DateTime.UtcNow,
      SnapshotJson = json,
      SnapshotKind = InspectorCapture.SnapshotEventName,
      SnapshotTruncated = truncated,
      StoreId = storeId,
      Render = render
    };

  private static ActionLogEntry Entry(string actionName) =>
    new()
    {
      Name = "CounterState." + actionName,
      ActionName = actionName,
      StateTypeName = "CounterState",
      Status = "Ok",
      Sequence = 0,
      DurationMilliseconds = 1,
      StartTimeUtc = DateTime.UtcNow
    };
}
