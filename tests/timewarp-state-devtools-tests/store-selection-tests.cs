#region Purpose
// Proves the State panel's store choice: a pin holds, null follows the live store, empty is the untagged bucket.
#endregion

#region Design
// StoreSelection is pure over the ListStores result and the pinned id, so these tests build the store list
// from an InspectorLog and do not start the inspector page.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class StoreSelection_Should
{
  private const string LiveStoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string NewerLiveStoreId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

  public static void KeepThePinWhenANewerStoreArrives()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Init(LiveStoreId, InspectorCapture.InteractiveRender));
    StoreSelection.Effective(inspectorLog.ListStores(), LiveStoreId).ShouldBe(LiveStoreId);

    inspectorLog.Add(Init(NewerLiveStoreId, InspectorCapture.InteractiveRender));
    StoreSelection.Effective(inspectorLog.ListStores(), LiveStoreId).ShouldBe(LiveStoreId);
    StoreSelection.Effective(inspectorLog.ListStores(), null).ShouldBe(NewerLiveStoreId);
  }

  public static void TreatAStoreWithNoRenderTagAsLive()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Init(LiveStoreId, ""));
    inspectorLog.Add(Init(NewerLiveStoreId, InspectorCapture.PrerenderRender));

    StoreSelection.Effective(inspectorLog.ListStores(), null).ShouldBe(LiveStoreId);
  }

  public static void TellTheUntaggedBucketApartFromNoPin()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Init("", ""));
    inspectorLog.Add(Init(LiveStoreId, InspectorCapture.InteractiveRender));

    StoreSelection.Effective(inspectorLog.ListStores(), null).ShouldBe(LiveStoreId);
    StoreSelection.Effective(inspectorLog.ListStores(), "").ShouldBe("");
  }

  public static void FollowTheDefaultWhenThePinnedStoreIsGone()
  {
    InspectorLog inspectorLog = new();
    inspectorLog.Add(Init(LiveStoreId, InspectorCapture.InteractiveRender));
    StoreSelection.Effective(inspectorLog.ListStores(), NewerLiveStoreId).ShouldBe(LiveStoreId);

    inspectorLog.Clear(raiseChanged: false);
    StoreSelection.Effective(inspectorLog.ListStores(), LiveStoreId).ShouldBe("");
    StoreSelection.Default(inspectorLog.ListStores()).ShouldBeNull();
  }

  public static void ExplainFollowLiveFromOneSentence()
  {
    StoreSelection.FollowLiveHelp.ShouldBe(
      "Follow live follows the newest non-prerender store and switches when a newer one appears.");
    StoreSelection.PickerHelp.ShouldBe("Choose a store to pin. " + StoreSelection.FollowLiveHelp);
  }

  private static ActionLogEntry Init(string storeId, string render) =>
    new()
    {
      Name = "CounterState.init",
      ActionName = "init",
      StateTypeName = "CounterState",
      Status = "Ok",
      Sequence = 0,
      DurationMilliseconds = 1,
      StartTimeUtc = DateTime.UtcNow,
      SnapshotJson = """{"count":0}""",
      SnapshotKind = InspectorCapture.SnapshotEventName,
      StoreId = storeId,
      Render = render
    };
}
