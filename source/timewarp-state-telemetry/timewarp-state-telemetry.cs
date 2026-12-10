#region Purpose
// Public ActivitySource consumers register with OpenTelemetry AddSource.
#endregion

#region Design
// A single static ActivitySource with a const name, so TelemetryBehavior and the host's AddSource call always agree
// on the source name. The value is InspectorCapture.ActivitySourceName, the one definition the DevTools viewer reads.

// OpenTelemetry source for TimeWarp.State action spans.
// Register the source in the host:
// tracing.AddSource(TimeWarpStateTelemetry.ActivitySourceName).
#endregion

namespace TimeWarp.State.Telemetry;

public static class TimeWarpStateTelemetry
{
  public const string ActivitySourceName = InspectorCapture.ActivitySourceName;

  public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);
}
