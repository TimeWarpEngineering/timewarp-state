#region Purpose
// Stand in for POST /ingest/spans in exporter tests.
#endregion

#region Design
// Deliver the first JSON envelope to the test without a listening socket or viewer.
#endregion

namespace TimeWarp.State.DevTools.Tests;

internal sealed class SpanIngestHandler : HttpMessageHandler
{
  public static readonly Uri EndpointUri = new("http://localhost/ingest/spans");
  private readonly TaskCompletionSource<SpanIngestDocument> ReceivedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public Task<SpanIngestDocument> ReceiveAsync() => ReceivedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    if (request.Method != HttpMethod.Post || request.RequestUri != EndpointUri || request.Content is null)
    {
      return new HttpResponseMessage(HttpStatusCode.BadRequest);
    }

    string body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    SpanIngestDocument spanIngestDocument = JsonSerializer.Deserialize(body, SpanIngestJsonContext.Default.SpanIngestDocument)!;
    ReceivedTaskCompletionSource.TrySetResult(spanIngestDocument);
    return new HttpResponseMessage(HttpStatusCode.OK);
  }
}
