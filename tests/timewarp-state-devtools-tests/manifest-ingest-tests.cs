#region Purpose
// Proves the manifest channel: the ingest route, the registry, the export URI and the no-op publisher.
#endregion

#region Design
// The endpoint is reachable by any local page, so the body is untrusted: JSON content type only, size capped,
// malformed bodies are 400 and invalid manifest entries are skipped. The publisher must never throw when DevTools
// is down, and the registration must do nothing when TIMEWARP_STATE_DEVTOOLS_ENDPOINT is unset.

// The DevTools assembly declares InspectorState, so it has a manifest and PublishAsync really sends a request.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class ManifestIngestEndpoint_Should
{
  public static async Task StoreAValidManifest()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    HttpResponseMessage httpResponseMessage = await Post(httpClient, Document(CounterManifest("App")));
    httpResponseMessage.EnsureSuccessStatusCode();
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);

    IReadOnlyList<StateManifest> stored = webApplicationFactory.Services.GetRequiredService<InspectorManifest>().Snapshot();
    stored.Count.ShouldBe(1);
    stored[0].AssemblyName.ShouldBe("App");
    stored[0].States[0].Name.ShouldBe("CounterState");
    stored[0].States[0].Actions[0].CatalogName.ShouldBe("Counter.Add");
  }

  public static async Task RejectANonJsonContentTypeWith415()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new("""{"Manifests":[]}""", Encoding.UTF8, "text/plain");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/manifest", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
  }

  public static async Task RejectAnOversizedBodyWith413()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    string padding = new('x', ManifestIngestEndpoint.MaxBodyBytes + 1024);
    using StringContent stringContent = new($$"""{"Manifests":[],"Pad":"{{padding}}"}""", Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/manifest", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
  }

  public static async Task RejectMalformedJsonWith400()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new("{not json", Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/manifest", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  public static async Task RejectANullManifestsListWith400()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new("""{"Manifests":null}""", Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/manifest", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  public static async Task SkipInvalidManifestEntries()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    ManifestIngestDocument manifestIngestDocument = new();
    manifestIngestDocument.Manifests.Add("not json");
    manifestIngestDocument.Manifests.Add("""{"states":[]}""");
    manifestIngestDocument.Manifests.Add("[]");
    manifestIngestDocument.Manifests.Add(null!);
    manifestIngestDocument.Manifests.Add(new string('x', ManifestIngestEndpoint.MaxManifestLength + 1));
    manifestIngestDocument.Manifests.Add(CounterManifest("Good"));
    HttpResponseMessage httpResponseMessage = await Post(httpClient, manifestIngestDocument);
    httpResponseMessage.EnsureSuccessStatusCode();
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);
    webApplicationFactory.Services.GetRequiredService<InspectorManifest>().Snapshot().Select(stateManifest => stateManifest.AssemblyName).ShouldBe(["Good"]);
  }

  public static async Task ReadAtMostTheManifestsPerRequestLimit()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    ManifestIngestDocument manifestIngestDocument = new();
    for (int index = 0; index < ManifestIngestEndpoint.MaxManifestsPerRequest + 5; index++)
    {
      manifestIngestDocument.Manifests.Add(CounterManifest("App" + index));
    }

    HttpResponseMessage httpResponseMessage = await Post(httpClient, manifestIngestDocument);
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(ManifestIngestEndpoint.MaxManifestsPerRequest);
  }

  internal static string CounterManifest(string assembly) =>
    $$"""{"version":1,"assembly":"{{assembly}}","states":[{"type":"App.CounterState","name":"CounterState","persistent":null,"clone":"generated","actions":[{"type":"App.CounterState+AddActionSet+Action","name":"AddActionSet.Action","method":"Add","parameters":[{"name":"amount","type":"int","default":"1","required":false}],"catalog":"Counter.Add","tracked":false}]}]}""";

  private static ManifestIngestDocument Document(params string[] manifests) =>
    new()
    {
      Manifests = [.. manifests]
    };

  private static Task<HttpResponseMessage> Post(HttpClient httpClient, ManifestIngestDocument manifestIngestDocument) =>
    httpClient.PostAsJsonAsync("/ingest/manifest", manifestIngestDocument, ManifestIngestJsonContext.Default.ManifestIngestDocument);
}

public class InspectorManifest_Should
{
  public static void ReplaceTheManifestOfTheSameAssemblyAndRaiseChanged()
  {
    InspectorManifest inspectorManifest = new();
    int changes = 0;
    inspectorManifest.Changed += () => changes++;

    inspectorManifest.Set(StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("App"))).ShouldBeTrue();
    inspectorManifest.Set(StateManifest.Parse("""{"version":1,"assembly":"App","states":[]}""")).ShouldBeTrue();

    changes.ShouldBe(2);
    IReadOnlyList<StateManifest> stored = inspectorManifest.Snapshot();
    stored.Count.ShouldBe(1);
    stored[0].States.Count.ShouldBe(0);
  }

  public static void StoreABatchAndRaiseChangedOnce()
  {
    InspectorManifest inspectorManifest = new();
    int changes = 0;
    inspectorManifest.Changed += () => changes++;

    inspectorManifest.SetAll
    (
      [
        StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("A")),
        StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("B")),
        StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("A"))
      ]
    ).ShouldBe(3);

    changes.ShouldBe(1);
    inspectorManifest.Snapshot().Select(stateManifest => stateManifest.AssemblyName).ShouldBe(["A", "B"]);
    inspectorManifest.SetAll([]).ShouldBe(0);
    changes.ShouldBe(1);
  }

  public static void RefuseANewAssemblyPastTheCap()
  {
    InspectorManifest inspectorManifest = new();
    for (int index = 0; index < InspectorManifest.MaxAssemblies; index++)
    {
      inspectorManifest.Set(StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("App" + index))).ShouldBeTrue();
    }

    inspectorManifest.Set(StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("Extra"))).ShouldBeFalse();
    inspectorManifest.Set(StateManifest.Parse(ManifestIngestEndpoint_Should.CounterManifest("App0"))).ShouldBeTrue();
    inspectorManifest.Snapshot().Count.ShouldBe(InspectorManifest.MaxAssemblies);
  }
}

public class DevToolsManifestPublisher_Should
{
  public static void BuildTheManifestIngestUri()
  {
    TimeWarpStateDevToolsExport.ManifestIngestUri(new Uri("http://localhost:5288")).AbsoluteUri
      .ShouldBe("http://localhost:5288/ingest/manifest");
    TimeWarpStateDevToolsExport.ManifestIngestUri(new Uri("http://localhost:5288/")).AbsoluteUri
      .ShouldBe("http://localhost:5288/ingest/manifest");
  }

  public static void RegisterNothingWithoutTheEndpointVariable()
  {
    WithEndpoint(null, () =>
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddTimeWarpStateDevToolsManifest(typeof(DevToolsManifestPublisher_Should).Assembly);
      serviceCollection.Count.ShouldBe(0);
    });
  }

  public static void RegisterAHostedServiceWithTheEndpointVariable()
  {
    WithEndpoint("http://localhost:5288", () =>
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddTimeWarpStateDevToolsManifest(typeof(DevToolsManifestPublisher_Should).Assembly);
      serviceCollection.Count(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IHostedService)).ShouldBe(1);
    });
  }

  public static void ContributeNothingFromAnAssemblyWithoutAManifest()
  {
    DevToolsManifestPublisher.CollectManifests([typeof(string).Assembly]).ShouldBeEmpty();
  }

  public static void CollectTheManifestOfAnAssemblyWithStates()
  {
    DevToolsManifestPublisher.CollectManifests([typeof(InspectorManifest).Assembly]).Count.ShouldBe(1);
  }

  public static async Task NotThrowWhenDevToolsIsDown()
  {
    using DevToolsManifestPublisher devToolsManifestPublisher = new(new Uri("http://127.0.0.1:1/ingest/manifest"), [typeof(InspectorManifest).Assembly]);
    await devToolsManifestPublisher.StartAsync(CancellationToken.None);
    (await devToolsManifestPublisher.PublishAsync(CancellationToken.None)).ShouldBeFalse();
  }

  private static void WithEndpoint(string? value, Action action)
  {
    string? previous = Environment.GetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
    try
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, value);
      action();
    }
    finally
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, previous);
    }
  }
}
