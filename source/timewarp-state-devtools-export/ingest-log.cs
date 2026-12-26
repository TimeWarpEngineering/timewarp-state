#region Purpose
// Report one warning per outage and one recovery per sender.
#endregion

#region Design
// Directly constructed server senders fall back to Trace. The eager browser listener
// writes to the console because browser Trace output can disappear without a debugger.
// The server batch processor silences diagnostics before draining queued spans.
#endregion

namespace TimeWarp.State.DevTools.Export;

internal sealed class IngestLog(Uri endpointUri, ILogger? logger = null)
{
  private int Failed;
  private volatile bool Stopping;

  public void StopLogging() => Stopping = true;

  public bool Record(HttpResponseMessage httpResponseMessage)
  {
    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      Failure($"HTTP {(int)httpResponseMessage.StatusCode} ({httpResponseMessage.StatusCode})");
      return false;
    }

    if (!Stopping && Interlocked.Exchange(ref Failed, 0) != 0)
    {
      if (logger is null)
      {
#if DEVTOOLS_WASM
        TimeWarp.Terminal.Terminal.Out.WriteLine($"DevTools sending to {endpointUri} recovered.");
#else
        Trace.TraceInformation("DevTools sending to {0} recovered.", endpointUri);
#endif
      }
      else
      {
        logger.LogInformation("DevTools sending to {Endpoint} recovered.", endpointUri);
      }
    }

    return true;
  }

  public void Failure(string reason, Exception? exception = null)
  {
    if (Stopping || Interlocked.Exchange(ref Failed, 1) != 0)
    {
      return;
    }

    if (logger is null)
    {
#if DEVTOOLS_WASM
      TimeWarp.Terminal.Terminal.Error.WriteLine($"DevTools sending to {endpointUri} failed. {reason} {exception}");
#else
      Trace.TraceWarning("DevTools sending to {0} failed. {1} {2}", endpointUri, reason, exception);
#endif
    }
    else
    {
      logger.LogWarning(exception, "DevTools sending to {Endpoint} failed. {Reason}", endpointUri, reason);
    }
  }
}
