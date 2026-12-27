#region Purpose
// Pin the schema v2 state identity and snapshot reason vocabulary for viewer compatibility.
#endregion

#region Design
// The reader and writers share constants. Assert their literal wire values independently.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class InspectorCapture_Should
{
  public static void DefineTheVersionTwoTagsAndReasons()
  {
    InspectorCapture.CancelledTagName.ShouldBe("timewarp.state.cancelled");
    InspectorCapture.StateFullNameTagName.ShouldBe("timewarp.state.state_full_name");
    InspectorCapture.SnapshotReasonTagName.ShouldBe("timewarp.state.snapshot_reason");
    InspectorCapture.SnapshotOptionOff.ShouldBe("option_off");
    InspectorCapture.SnapshotNoTypeInfo.ShouldBe("no_type_info");
    InspectorCapture.SnapshotSerializationFailed.ShouldBe("serialization_failed");
    InspectorCapture.SnapshotUnchanged.ShouldBe("unchanged");
    InspectorCapture.RemovedEventName.ShouldBe("state.removed");
  }
}
