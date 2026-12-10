#region Purpose
// Proves the ingest envelope version: the acceptance rule, both routes, and the three writers.
#endregion

#region Design
// Both routes read one number, IngestSchema.CurrentVersion. A missing SchemaVersion and 0 read as version 1, so
// emitters that predate the property keep working. Any value the rule refuses is 400. Unknown fields are ignored.
// The writers are checked on the wire: the server exporter in span-exporter-tests, the browser exporter through a
// handler that keeps the body, and the manifest publisher through an HttpListener, because it owns its HttpClient.
// The manifest entry carries "version":1 of its own (StateManifest.Version); an envelope version of 2 is still refused.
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

public class SpanIngestSchemaVersion_Should
{
  public static async Task AcceptAMissingVersion() =>
    await PostExpect("""{"Spans":[]}""", HttpStatusCode.OK);

  public static async Task AcceptVersionZero() =>
    await PostExpect("""{"SchemaVersion":0,"Spans":[]}""", HttpStatusCode.OK);

  public static async Task AcceptVersionOne() =>
    await PostExpect("""{"SchemaVersion":1,"Spans":[]}""", HttpStatusCode.OK);

  public static async Task RejectANewerVersionWith400() =>
    await PostExpect("""{"SchemaVersion":2,"Spans":[]}""", HttpStatusCode.BadRequest);

  public static async Task RejectANegativeVersionWith400() =>
    await PostExpect("""{"SchemaVersion":-1,"Spans":[]}""", HttpStatusCode.BadRequest);

  public static async Task RejectANonNumericVersionWith400() =>
    await PostExpect("""{"SchemaVersion":"1","Spans":[]}""", HttpStatusCode.BadRequest);

  public static async Task IgnoreUnknownFields()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    string json =
      $$$"""{"SchemaVersion":1,"Future":{"x":1},"Spans":[{"Name":"CounterState.Add","Extra":true,"Attributes":{"{{{InspectorCapture.StateTypeTagName}}}":"CounterState","{{{InspectorCapture.ActionTagName}}}":"Add"}}]}""";
    using StringContent stringContent = new(json, Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(SpanIngestEndpoint.Route, stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);
  }

  private static async Task PostExpect(string json, HttpStatusCode expectedHttpStatusCode)
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new(json, Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(SpanIngestEndpoint.Route, stringContent);
    httpResponseMessage.StatusCode.ShouldBe(expectedHttpStatusCode);
  }
}

public class ManifestIngestSchemaVersion_Should
{
  public static async Task AcceptAMissingVersion() =>
    await PostExpect(Body(null), HttpStatusCode.OK);

  public static async Task AcceptVersionZero() =>
    await PostExpect(Body("0"), HttpStatusCode.OK);

  public static async Task AcceptVersionOne() =>
    await PostExpect(Body("1"), HttpStatusCode.OK);

  public static async Task RejectANewerVersionWith400() =>
    await PostExpect(Body("2"), HttpStatusCode.BadRequest);

  public static async Task RejectANegativeVersionWith400() =>
    await PostExpect(Body("-1"), HttpStatusCode.BadRequest);

  public static async Task KeepTheEnvelopeVersionApartFromTheManifestVersion()
  {
    await PostExpect(Body("2"), HttpStatusCode.BadRequest);
    ManifestIngestEndpoint_Should.CounterManifest("App").ShouldContain("\"version\":1");
  }

  public static async Task IgnoreUnknownFields()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    string manifest = JsonSerializer.Serialize(ManifestIngestEndpoint_Should.CounterManifest("App"));
    string json = $$"""{"SchemaVersion":1,"Future":[1,2],"Manifests":[{{manifest}}]}""";
    using StringContent stringContent = new(json, Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(ManifestIngestEndpoint.Route, stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);
  }

  private static string Body(string? schemaVersion)
  {
    string manifest = JsonSerializer.Serialize(ManifestIngestEndpoint_Should.CounterManifest("App"));
    return schemaVersion is null
      ? $$"""{"Manifests":[{{manifest}}]}"""
      : $$"""{"SchemaVersion":{{schemaVersion}},"Manifests":[{{manifest}}]}""";
  }

  private static async Task PostExpect(string json, HttpStatusCode expectedHttpStatusCode)
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new(json, Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(ManifestIngestEndpoint.Route, stringContent);
    httpResponseMessage.StatusCode.ShouldBe(expectedHttpStatusCode);
  }
}

public class IngestWriters_Should
{
  public static async Task StampTheCurrentVersionOnTheWasmExporterPost()
  {
    BodyCapturingHandler bodyCapturingHandler = new();
    using (DevToolsWasmExporter devToolsWasmExporter = new(new Uri("http://127.0.0.1:1/ingest/spans"), bodyCapturingHandler, TimeSpan.Zero))
    {
      using ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
      using Activity activity = activitySource.StartActivity("WasmCounterState.IncrementCount")!;
      activity.ShouldNotBeNull();
      activity.SetTag(InspectorCapture.StateTypeTagName, "WasmCounterState");
      activity.SetTag(InspectorCapture.ActionTagName, "IncrementCount");
      activity.Stop();

      for (int attempt = 0; attempt < 100 && bodyCapturingHandler.Body is null; attempt++)
      {
        await Task.Delay(20);
      }
    }

    bodyCapturingHandler.Body.ShouldNotBeNull();
    JsonSerializer.Deserialize(bodyCapturingHandler.Body, SpanIngestJsonContext.Default.SpanIngestDocument)!.SchemaVersion
      .ShouldBe(IngestSchema.CurrentVersion);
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
        [typeof(InspectorManifest).Assembly]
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

  private sealed class BodyCapturingHandler : HttpMessageHandler
  {
    private string? body;

    public string? Body => Volatile.Read(ref body);

    protected override async Task<HttpResponseMessage> SendAsync
    (
      HttpRequestMessage request,
      CancellationToken cancellationToken
    )
    {
      string text = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
      Interlocked.CompareExchange(ref body, text, null);
      return new HttpResponseMessage(HttpStatusCode.OK);
    }
  }
}
