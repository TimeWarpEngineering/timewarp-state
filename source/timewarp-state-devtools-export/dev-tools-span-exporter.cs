#region Purpose
// Posts completed TimeWarp.State activities to the DevTools ingest endpoint.
#endregion

#region Design
// BaseExporter.Export is synchronous; the batch processor calls it off the request thread.
// HttpClient.Send stays on that thread. Failures return Failure and do not throw, so a stopped
// inspector cannot fail the inspected app. Only ActivitySource TimeWarp.State is copied.
// Framework sources (Microsoft.AspNetCore, Microsoft.AspNetCore.Components,
// Microsoft.AspNetCore.Components.Server.Circuits, Microsoft.AspNetCore.SignalR.Server) are not
// copied, so a host that subscribes to them for the Aspire dashboard does not fill the inspector.
// InspectorCapture drops the inspector's own spans before the POST. This path is the server
// exporter. The browser uses TimeWarp.State.DevTools.Wasm because this Send cannot run there.
// A copied span with no timewarp.state.runtime tag is stamped server.

// Builds the JSON document for activity, or null when the span is not captured.
#endregion

namespace TimeWarp.State.DevTools.Export;

public sealed class DevToolsSpanExporter : BaseExporter<Activity>
{
  private readonly HttpClient HttpClient;
  private readonly Uri IngestUri;

  private readonly IngestLog IngestLog;
  private volatile bool Disposed;

  public DevToolsSpanExporter(Uri ingestUri) : this(ingestUri, null)
  {
  }

  internal DevToolsSpanExporter(Uri ingestUri, ILogger? logger)
  {
    ArgumentNullException.ThrowIfNull(ingestUri);
    if (!ingestUri.IsAbsoluteUri)
    {
      throw new ArgumentException("Ingest URI must be absolute.", nameof(ingestUri));
    }

    IngestUri = ingestUri;
    IngestLog = new(ingestUri, logger);
    HttpClient = new HttpClient
    {
      Timeout = TimeSpan.FromSeconds(2)
    };
  }

  internal void StopLogging() => IngestLog.StopLogging();

  public override ExportResult Export(in Batch<Activity> batch)
  {
    List<Activity> activities = [];
    foreach (Activity activity in batch)
    {
      activities.Add(activity);
    }

    return ExportActivities(activities);
  }

  internal static SpanIngestItem? BuildItem(Activity activity)
  {
    ArgumentNullException.ThrowIfNull(activity);
    if (!ShouldExport(activity))
    {
      return null;
    }

    SpanIngestItem? spanIngestItem = SpanIngestMapping.FromActivity(activity);
    if (spanIngestItem is null)
    {
      return null;
    }

    if (!spanIngestItem.Attributes.ContainsKey(InspectorCapture.RuntimeTagName))
    {
      spanIngestItem.Attributes[InspectorCapture.RuntimeTagName] = InspectorCapture.ServerRuntime;
    }

    return spanIngestItem;
  }

  internal static bool ShouldExport(Activity activity)
  {
    if (!string.Equals(activity.Source.Name, InspectorCapture.ActivitySourceName, StringComparison.Ordinal))
    {
      return false;
    }

    string? stateTypeName = Tag(activity, InspectorCapture.StateTypeTagName);
    string? inspectorTag = Tag(activity, InspectorCapture.InspectorTagName);
    return InspectorCapture.ShouldCapture(stateTypeName, inspectorTag);
  }

  internal ExportResult ExportActivities(IReadOnlyList<Activity> activities)
  {
    List<SpanIngestItem> spans = [];
    foreach (Activity activity in activities)
    {
      SpanIngestItem? spanIngestItem = BuildItem(activity);
      if (spanIngestItem is not null)
      {
        spans.Add(spanIngestItem);
      }
    }

    if (spans.Count == 0)
    {
      return ExportResult.Success;
    }

    using IDisposable suppressionDisposable = SuppressInstrumentationScope.Begin();
    ExportResult exportResult = ExportResult.Success;
    foreach (byte[]? body in SpanBatches.Encode(spans))
    {
      if (Disposed)
      {
        break;
      }

      if (body is null)
      {
        IngestLog.Failure("A single span exceeds the ingest byte limit.");
        exportResult = ExportResult.Failure;
        continue;
      }

      try
      {
        using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, IngestUri)
        {
          Content = new ByteArrayContent(body)
        };
        httpRequestMessage.Content.Headers.ContentType = new("application/json");
        using HttpResponseMessage httpResponseMessage = HttpClient.Send(httpRequestMessage, CancellationToken.None);
        if (Disposed)
        {
          break;
        }

        if (!IngestLog.Record(httpResponseMessage))
        {
          exportResult = ExportResult.Failure;
        }
      }
      catch (Exception exception) when (exception is not OutOfMemoryException)
      {
        if (!Disposed)
        {
          IngestLog.Failure("Span post failed.", exception);
          exportResult = ExportResult.Failure;
        }
      }
    }

    return exportResult;
  }

  protected override void Dispose(bool disposing)
  {
    if (disposing)
    {
      Disposed = true;
      HttpClient.Dispose();
    }

    base.Dispose(disposing);
  }

  private static string? Tag(Activity activity, string name)
  {
    object? value = activity.GetTagItem(name);
    return value as string ?? value?.ToString();
  }
}
