#region Purpose
// Report one warning per outage and one recovery per sender.
#endregion

#region Design
// Directly constructed exporters and the eager browser listener have no host logger.
// Trace keeps diagnostics available there without requiring a service provider.
#endregion

namespace TimeWarp.State.DevTools.Export;

internal sealed class IngestLog(Uri endpointUri, ILogger? logger = null)
{
  private int Failed;

  public bool Record(HttpResponseMessage httpResponseMessage)
  {
    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      Failure($"HTTP {(int)httpResponseMessage.StatusCode} ({httpResponseMessage.StatusCode})");
      return false;
    }

    if (Interlocked.Exchange(ref Failed, 0) != 0)
    {
      if (logger is null)
      {
        Trace.TraceInformation("DevTools sending to {0} recovered.", endpointUri);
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
    if (Interlocked.Exchange(ref Failed, 1) != 0)
    {
      return;
    }

    if (logger is null)
    {
      Trace.TraceWarning("DevTools sending to {0} failed. {1} {2}", endpointUri, reason, exception);
    }
    else
    {
      logger.LogWarning(exception, "DevTools sending to {Endpoint} failed. {Reason}", endpointUri, reason);
    }
  }
}
