#region Purpose
// Checks the ingest version rule and the envelopes sent by the exporters.
#endregion

#region Design
// Capture browser posts in memory. The manifest publisher owns its client and posts to a loopback listener.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class IngestSchema_Should
{
  public static void SplitAtTheEncodedByteLimitAndKeepNeighborsOfAnOversizedSpan()
  {
    SpanIngestItem firstSpanIngestItem = new() { Name = "é" };
    SpanIngestItem secondSpanIngestItem = new();
    int overhead = SpanBatches.Encode([firstSpanIngestItem, secondSpanIngestItem]).Single()!.Length;
    secondSpanIngestItem.Name = new string('x', IngestSchema.MaxBodyBytes - overhead);
    SpanIngestItem oversizedSpanIngestItem = new() { Name = new string('x', IngestSchema.MaxBodyBytes) };
    byte[]?[] bodies = SpanBatches.Encode([firstSpanIngestItem, secondSpanIngestItem, firstSpanIngestItem, oversizedSpanIngestItem, firstSpanIngestItem]).ToArray();

    bodies.Length.ShouldBe(4);
    bodies[0]!.Length.ShouldBe(1024 * 1024);
    bodies[2].ShouldBeNull();
    string[] names = bodies.OfType<byte[]>()
      .SelectMany(body => JsonSerializer.Deserialize(body, SpanIngestJsonContext.Default.SpanIngestDocument)!.Spans)
      .Select(spanIngestItem => spanIngestItem.Name).ToArray();
    names.ShouldBe(new[] { firstSpanIngestItem.Name, secondSpanIngestItem.Name, firstSpanIngestItem.Name, firstSpanIngestItem.Name });
  }

  public static void StartAtVersionOne()
  {
    IngestSchema.CurrentVersion.ShouldBe(1);
  }

  public static void ReadAMissingVersionAsVersionOne()
  {
    IngestSchema.Normalize(IngestSchema.MissingVersion).ShouldBe(1);
    IngestSchema.Normalize(1).ShouldBe(1);
    IngestSchema.Normalize(7).ShouldBe(7);
  }

  public static void AcceptMissingZeroAndTheCurrentVersion()
  {
    IngestSchema.IsAccepted(IngestSchema.MissingVersion).ShouldBeTrue();
    IngestSchema.IsAccepted(1).ShouldBeTrue();
    IngestSchema.IsAccepted(IngestSchema.CurrentVersion).ShouldBeTrue();
  }

  public static void RejectEveryOtherVersion()
  {
    IngestSchema.IsAccepted(IngestSchema.CurrentVersion + 1).ShouldBeFalse();
    IngestSchema.IsAccepted(-1).ShouldBeFalse();
    IngestSchema.IsAccepted(int.MaxValue).ShouldBeFalse();
    IngestSchema.IsAccepted(int.MinValue).ShouldBeFalse();
  }

  public static void WriteSchemaVersionInPascalCaseBesideTheList()
  {
    string spans = JsonSerializer.Serialize
    (
      new SpanIngestDocument { SchemaVersion = IngestSchema.CurrentVersion },
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    spans.ShouldBe("""{"SchemaVersion":1,"Spans":[]}""");

    string manifests = JsonSerializer.Serialize
    (
      new ManifestIngestDocument { SchemaVersion = IngestSchema.CurrentVersion },
      ManifestIngestJsonContext.Default.ManifestIngestDocument
    );
    manifests.ShouldBe("""{"SchemaVersion":1,"Manifests":[]}""");
  }
}

public class IngestWriters_Should
{
  public static async Task StampTheCurrentVersionOnTheWasmExporterPost()
  {
    SpanIngestHandler spanIngestHandler = new();
    using (DevToolsWasmExporter devToolsWasmExporter = new(SpanIngestHandler.EndpointUri, spanIngestHandler, TimeSpan.Zero))
    {
      using ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
      using Activity activity = activitySource.StartActivity("WasmCounterState.IncrementCount")!;
      activity.ShouldNotBeNull();
      activity.SetTag(InspectorCapture.StateTypeTagName, "WasmCounterState");
      activity.SetTag(InspectorCapture.ActionTagName, "IncrementCount");
      activity.Stop();

      (await spanIngestHandler.ReceiveAsync()).SchemaVersion.ShouldBe(IngestSchema.CurrentVersion);
    }
  }

  public static async Task StampTheCurrentVersionOnTheManifestPublisherPost()
  {
    using HttpListener httpListener = new();
    int port = FreePort();
    httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
    httpListener.Start();
    string body = "";
    Task serve = Task.Run(() =>
    {
      HttpListenerContext httpListenerContext = httpListener.GetContext();
      using StreamReader streamReader = new(httpListenerContext.Request.InputStream);
      body = streamReader.ReadToEnd();
      httpListenerContext.Response.StatusCode = 200;
      httpListenerContext.Response.Close();
    });
    try
    {
      using DevToolsManifestPublisher devToolsManifestPublisher = new
      (
        new Uri($"http://127.0.0.1:{port}/ingest/manifest"),
        [typeof(InspectedApp.Program).Assembly]
      );
      (await devToolsManifestPublisher.PublishAsync(CancellationToken.None)).ShouldBeTrue();
      serve.Wait(TimeSpan.FromSeconds(5)).ShouldBeTrue();
      ManifestIngestDocument manifestIngestDocument = JsonSerializer.Deserialize(body, ManifestIngestJsonContext.Default.ManifestIngestDocument)!;
      manifestIngestDocument.SchemaVersion.ShouldBe(IngestSchema.CurrentVersion);
      manifestIngestDocument.Manifests.Count.ShouldBe(1);
    }
    finally
    {
      httpListener.Stop();
    }
  }

  public static async Task RetryRefusedManifestsWithoutBlockingStartupAndReportRecovery()
  {
    using HttpListener httpListener = new();
    int port = FreePort();
    httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
    httpListener.Start();
    using StringWriter stringWriter = new();
    using TextWriterTraceListener textWriterTraceListener = new(stringWriter);
    Trace.Listeners.Add(textWriterTraceListener);
    try
    {
      using DevToolsManifestPublisher devToolsManifestPublisher = new
      (
        new Uri($"http://127.0.0.1:{port}/ingest/manifest"),
        [typeof(InspectedApp.Program).Assembly]
      );
      await devToolsManifestPublisher.StartAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(1));
      foreach (int status in new[] { 503, 502, 200 })
      {
        HttpListenerContext httpListenerContext = await httpListener.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await httpListenerContext.Request.InputStream.CopyToAsync(Stream.Null);
        httpListenerContext.Response.StatusCode = status;
        httpListenerContext.Response.Close();
      }

      await devToolsManifestPublisher.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(2));
      stringWriter.ToString().ShouldContain("HTTP 503");
      stringWriter.ToString().ShouldNotContain("HTTP 502");
      stringWriter.ToString().ShouldContain("recovered");
    }
    finally
    {
      Trace.Listeners.Remove(textWriterTraceListener);
    }
  }

  public static async Task DeliverTheManifestWhenTheViewerStartsThreeSecondsLater()
  {
    using HttpListener httpListener = new();
    int port = FreePort();
    httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
    using DevToolsManifestPublisher devToolsManifestPublisher = new
    (
      new Uri($"http://127.0.0.1:{port}/ingest/manifest"),
      [typeof(InspectedApp.Program).Assembly]
    );
    await devToolsManifestPublisher.StartAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(1));
    await Task.Delay(TimeSpan.FromSeconds(3));
    httpListener.Start();
    HttpListenerContext httpListenerContext = await httpListener.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
    using StreamReader streamReader = new(httpListenerContext.Request.InputStream);
    string body = await streamReader.ReadToEndAsync();
    httpListenerContext.Response.Close();
    await devToolsManifestPublisher.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(2));
    JsonSerializer.Deserialize(body, ManifestIngestJsonContext.Default.ManifestIngestDocument)!.Manifests.Count.ShouldBe(1);
  }

  private static int FreePort()
  {
    using Socket socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
    return ((IPEndPoint)socket.LocalEndPoint!).Port;
  }
}
