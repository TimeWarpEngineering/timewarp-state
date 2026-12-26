#region Purpose
// Posts completed TimeWarp.State activities from the browser to the DevTools ingest endpoint.
#endregion

#region Design
// The server exporter's BatchActivityExportProcessor runs on a timer thread and calls HttpClient.Send.
// Browser WebAssembly has one thread and rejects that synchronous send. This type listens with
// ActivityListener, copies the span on ActivityStopped, and posts with HttpClient.SendAsync from an
// async loop started on the caller. The loop coalesces for a short delay, matching the server batch
// window. A full queue drops the oldest span. The exporter catches network and HTTP failures
// so a stopped inspector cannot throw into the app. It logs the first failure and recovery.
// Shutdown logs nothing. The last queued batch can be lost
// when the page goes away: there is no background thread to finish it, and sendBeacon is not used.
// The listener accepts only TimeWarp.State. Framework component spans on
// Microsoft.AspNetCore.Components stay in the browser activity tree and are not posted.
// Each posted item is stamped timewarp.state.runtime=wasm. FlushTask is public so tests can
// assert the loop completed and did not fault. InternalsVisibleTo would also expose the internal
// copies of the ingest document this package compiles, which collide with the public exporter
// types. Dispose does not wait for FlushTask: on WebAssembly that wait deadlocks the single thread.

// Completes when the flush loop stops. A failed post does not fault it.
// Waiting on it from the browser deadlocks the single thread. Dispose does not wait.
// Starts listening and posting to ingestUri.
// Absolute /ingest/spans URI.
// HTTP handler. Null uses the default handler, which is the browser fetch handler in WebAssembly.
// The exporter does not dispose a handler that the caller passed in.
// How long to wait after the first queued span before posting. Default is 200 ms.
// ingestUri is null.
// ingestUri is not absolute.
// coalesceDelay is negative.
// Do not wait for FlushTask. On WebAssembly that wait deadlocks the single thread.
#endregion

namespace TimeWarp.State.DevTools.Wasm;

public sealed class DevToolsWasmExporter : IDisposable
{
  private readonly HttpClient HttpClient;
  private readonly IngestLog IngestLog;
  private readonly Uri IngestUri;
  private readonly TimeSpan CoalesceDelay;
  private readonly Channel<SpanIngestItem> QueueChannel;
  private readonly ActivityListener ListenerActivityListener;
  private readonly CancellationTokenSource StopCancellationTokenSource = new();
  public Task FlushTask { get; }
  private int Disposed;

  public DevToolsWasmExporter(Uri ingestUri, HttpMessageHandler? httpMessageHandler = null, TimeSpan? coalesceDelay = null)
  {
    ArgumentNullException.ThrowIfNull(ingestUri);
    if (!ingestUri.IsAbsoluteUri)
    {
      throw new ArgumentException("Ingest URI must be absolute.", nameof(ingestUri));
    }

    TimeSpan delay = coalesceDelay ?? TimeSpan.FromMilliseconds(200);
    if (delay < TimeSpan.Zero)
    {
      throw new ArgumentOutOfRangeException(nameof(coalesceDelay), "Coalesce delay cannot be negative.");
    }

    IngestUri = ingestUri;
    CoalesceDelay = delay;
    IngestLog = new(ingestUri);
    HttpClient = httpMessageHandler is null
      ? new HttpClient { Timeout = TimeSpan.FromSeconds(2) }
      : new HttpClient(httpMessageHandler, disposeHandler: false)
      {
        Timeout = TimeSpan.FromSeconds(2)
      };

    QueueChannel = Channel.CreateBounded<SpanIngestItem>
    (
      new BoundedChannelOptions(512)
      {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true,
        SingleWriter = false
      }
    );

    ListenerActivityListener = new ActivityListener
    {
      ShouldListenTo = static activitySource => string.Equals
      (
        activitySource.Name,
        InspectorCapture.ActivitySourceName,
        StringComparison.Ordinal
      ),
      Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = OnStopped
    };
    ActivitySource.AddActivityListener(ListenerActivityListener);
    FlushTask = FlushLoopAsync();
  }

  public void Dispose()
  {
    if (Interlocked.Exchange(ref Disposed, 1) != 0)
    {
      return;
    }

    ListenerActivityListener.Dispose();
    StopCancellationTokenSource.Cancel();
    QueueChannel.Writer.TryComplete();
    HttpClient.Dispose();

    GC.SuppressFinalize(this);
  }

  private void OnStopped(Activity activity)
  {
    if (Volatile.Read(ref Disposed) != 0)
    {
      return;
    }

    try
    {
      SpanIngestItem? spanIngestItem = SpanIngestMapping.FromActivity(activity);
      if (spanIngestItem is null)
      {
        return;
      }

      spanIngestItem.Attributes[InspectorCapture.RuntimeTagName] = InspectorCapture.WasmRuntime;
      QueueChannel.Writer.TryWrite(spanIngestItem);
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
    }
  }

  private async Task FlushLoopAsync()
  {
    try
    {
      while (await QueueChannel.Reader.WaitToReadAsync(StopCancellationTokenSource.Token).ConfigureAwait(false))
      {
        if (CoalesceDelay > TimeSpan.Zero)
        {
          await Task.Delay(CoalesceDelay, StopCancellationTokenSource.Token).ConfigureAwait(false);
        }

        List<SpanIngestItem> batch = [];
        while (batch.Count < 64 && QueueChannel.Reader.TryRead(out SpanIngestItem? spanIngestItem))
        {
          batch.Add(spanIngestItem);
        }

        if (batch.Count > 0)
        {
          await PostAsync(batch).ConfigureAwait(false);
        }
      }
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
    }
  }

  private async Task PostAsync(List<SpanIngestItem> spans)
  {
    CancellationToken cancellationToken = StopCancellationTokenSource.Token;
    foreach (byte[]? body in SpanBatches.Encode(spans))
    {
      if (cancellationToken.IsCancellationRequested)
      {
        break;
      }

      if (body is null)
      {
        IngestLog.Failure("A single span exceeds the ingest byte limit.");
        continue;
      }

      try
      {
        using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, IngestUri)
        {
          Content = new ByteArrayContent(body)
        };
        httpRequestMessage.Content.Headers.ContentType = new("application/json");
        using HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested)
        {
          break;
        }

        IngestLog.Record(httpResponseMessage);
      }
      catch (Exception exception) when (exception is not OutOfMemoryException)
      {
        if (!cancellationToken.IsCancellationRequested)
        {
          IngestLog.Failure("Span post failed.", exception);
        }
      }
    }
  }
}
