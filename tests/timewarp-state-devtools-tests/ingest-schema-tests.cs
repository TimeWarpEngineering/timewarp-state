#region Purpose
// Checks the ingest version rule and the envelopes sent by the exporters.
#endregion

#region Design
// Capture browser posts in memory. The manifest publisher owns its client and posts to a loopback listener.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class IngestSchema_Should
{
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

  private static int FreePort()
  {
    using Socket socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
    return ((IPEndPoint)socket.LocalEndPoint!).Port;
  }
}
