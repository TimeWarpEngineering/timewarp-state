#region Purpose
// Logging EventIds for TimeWarp.State.Telemetry.
#endregion

#region Design
// Internal static class using the 2000+ range so ids do not collide with core ids 100 through 801 or Plus ids 1000 and above.
#endregion

namespace TimeWarp.State.Telemetry;

internal static class EventIds
{
  public static readonly EventId TelemetryBehavior_ConstructingEventId = new(2000, "TelemetryBehavior_Constructing");
  public static readonly EventId TelemetryBehavior_SnapshotSkippedEventId = new(2001, "TelemetryBehavior_SnapshotSkipped");
  public static readonly EventId TelemetryBehavior_SnapshotFailedEventId = new(2002, "TelemetryBehavior_SnapshotFailed");
}
