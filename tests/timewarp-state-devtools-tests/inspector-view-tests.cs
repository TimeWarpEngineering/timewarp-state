#region Purpose
// Proves InspectorView reads the log the way the Inspector page did before the split.
#endregion

#region Design
// InspectorView is the page's only query: filtered rows, the selected row with its diff, the shown
// store, and the fold. These checks drive the state through actions so the view sees real choices.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class InspectorView_Should
{
  private const string StoreA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

  public static async Task FilterRowsAndPairTheSelectionWithItsDiff()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    InspectorLog inspectorLog = webApplicationFactory.Services.GetRequiredService<InspectorLog>();
    inspectorLog.Add(Entry("Increment", """{"Count":1}"""));
    inspectorLog.Add(Entry("Increment", """{"Count":2}"""));
    inspectorLog.Add(Entry("Reset", """{"Count":0}"""));
    long second = inspectorLog.Snapshot()[1].Sequence;

    using IServiceScope serviceScope = webApplicationFactory.Services.CreateScope();
    ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();

    InspectorView inspectorView = InspectorView.Create(inspectorLog, store.GetState<InspectorState>());
    inspectorView.Entries.Count.ShouldBe(3);
    inspectorView.SelectedActionLogEntry.ShouldBeNull();
    inspectorView.SelectedDiffActionDiff.ShouldBeNull();
    inspectorView.StateAfterAction.ShouldBeFalse();
    inspectorView.StoreId.ShouldBe(StoreA);
    inspectorView.Folded.Single().Json.ShouldBe("""{"Count":0}""");

    await sender.Send(new InspectorState.SetFilterActionSet.Action("  incr  "));
    await sender.Send(new InspectorState.SelectEntryActionSet.Action(second));
    inspectorView = InspectorView.Create(inspectorLog, store.GetState<InspectorState>());
    inspectorView.Entries.Select(entry => entry.ActionName).ShouldBe(["Increment", "Increment"]);
    inspectorView.SelectedActionLogEntry.ShouldNotBeNull().Sequence.ShouldBe(second);
    InspectorView.ActionDiff actionDiff = inspectorView.SelectedDiffActionDiff.ShouldNotBeNull();
    actionDiff.actionLogEntry.ShouldBeSameAs(inspectorView.SelectedActionLogEntry);
    actionDiff.Result.Status.ShouldBe(StateDiff.Status.Changes);
    inspectorView.StateAfterAction.ShouldBeTrue();
    inspectorView.Folded.Single().Json.ShouldBe("""{"Count":2}""");
    inspectorView.States.ShouldBeEmpty();
  }

  public static void KeepEveryStateWhenTheFilterMatchesTheStoreOrIsEmpty()
  {
    FoldedState foldedState = new() { StateTypeName = "CounterState", Sequence = 1, Json = "{}", Truncated = false };
    FoldedState weatherFoldedState = new() { StateTypeName = "WeatherState", Sequence = 2, Json = "{}", Truncated = false };
    IReadOnlyList<FoldedState> folded = [foldedState, weatherFoldedState];

    InspectorView.FilterStates(folded, [], StoreA, "").ShouldBeSameAs(folded);
    InspectorView.FilterStates(folded, [], StoreA, "weather").ShouldBe([weatherFoldedState]);
    InspectorView.FilterStates(folded, [], StoreA, "nothing").ShouldBeEmpty();
  }

  private static ActionLogEntry Entry(string actionName, string snapshotJson) =>
    new()
    {
      Name = "CounterState." + actionName,
      ActionName = actionName,
      StateTypeName = "CounterState",
      Status = "Ok",
      Sequence = 0,
      DurationMilliseconds = 1,
      StartTimeUtc = DateTime.UtcNow,
      SnapshotJson = snapshotJson,
      SnapshotKind = InspectorCapture.SnapshotEventName,
      StoreId = StoreA,
      Render = "interactive"
    };
}
