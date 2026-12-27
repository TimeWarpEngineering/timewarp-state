#region Purpose
// Keep the last span posts silent during provider shutdown.
#endregion

#region Design
// OpenTelemetry drains the queue before shutting down the exporter. Stop logging
// here so the worker can still post while the viewer may already be stopping.
#endregion

namespace TimeWarp.State.DevTools.Export;

internal sealed class DevToolsBatchProcessor : BatchActivityExportProcessor
{
  private readonly DevToolsSpanExporter DevToolsSpanExporter;

  public DevToolsBatchProcessor(DevToolsSpanExporter devToolsSpanExporter, int scheduledDelayMilliseconds)
    : base(devToolsSpanExporter, scheduledDelayMilliseconds: scheduledDelayMilliseconds)
  {
    DevToolsSpanExporter = devToolsSpanExporter;
  }

  protected override bool OnShutdown(int timeoutMilliseconds)
  {
    DevToolsSpanExporter.StopLogging();
    return base.OnShutdown(timeoutMilliseconds);
  }
}
