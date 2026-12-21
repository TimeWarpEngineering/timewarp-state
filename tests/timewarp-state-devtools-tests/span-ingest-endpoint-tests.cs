#region Purpose
// Proves POST /ingest/spans rejects hostile input and survives null fields.
#endregion

#region Design
// The endpoint is reachable by any local page, so the body is untrusted: JSON content type only,
// size capped, and null members never reach the inspector page.
// Attribute keys are copied unchanged, including a key with no spaces, so the detail model can carry it.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class SpanIngestEndpoint_Should
{
  public static async Task RejectANonJsonContentTypeWith415()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new("""{"Spans":[]}""", System.Text.Encoding.UTF8, "text/plain");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/spans", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
  }

  public static async Task RejectAnOversizedBodyWith413()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    string padding = new('x', SpanIngestEndpoint.MaxBodyBytes + 1024);
    using StringContent stringContent = new($$"""{"Spans":[],"Pad":"{{padding}}"}""", System.Text.Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/spans", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
  }

  public static async Task RejectAChunkedOversizedBodyWith413()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    string padding = new('x', SpanIngestEndpoint.MaxBodyBytes + 1024);
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes($$"""{"Spans":[],"Pad":"{{padding}}"}""");
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/ingest/spans")
    {
      Content = new ChunkedContent(bytes)
    };
    httpRequestMessage.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
  }

  public static async Task CapSpansPerRequest()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    SpanIngestDocument spanIngestDocument = new();
    for (int index = 0; index < SpanIngestEndpoint.MaxSpansPerRequest + 20; index++)
    {
      spanIngestDocument.Spans.Add(AppSpan("Action" + index));
    }

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      spanIngestDocument,
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    httpResponseMessage.EnsureSuccessStatusCode();
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(SpanIngestEndpoint.MaxSpansPerRequest);
  }

  public static async Task RejectANullSpansListWith400()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new("""{"Spans":null}""", System.Text.Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/spans", stringContent);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  public static async Task NormalizeNullFieldsAndSkipNullItems()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    const string body = """
      {"Spans":[
        null,
        {"Name":null,"Status":null,"SpanId":null,"Attributes":null,"Events":null},
        {"Name":"CounterState.Go","Status":null,"Attributes":{"timewarp.state.state_type":"CounterState","timewarp.state.action":"Go"},"Events":[null,{"Name":"state.snapshot","Attributes":null},{"Name":"state.snapshot","Attributes":{"snapshot.json":null}}]}
      ]}
      """;
    using StringContent stringContent = new(body, System.Text.Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("/ingest/spans", stringContent);
    httpResponseMessage.EnsureSuccessStatusCode();

    InspectorLog inspectorLog = webApplicationFactory.Services.GetRequiredService<InspectorLog>();
    inspectorLog.Snapshot().Count.ShouldBe(2);
    foreach (ActionLogEntry actionLogEntry in inspectorLog.Snapshot())
    {
      actionLogEntry.Name.ShouldNotBeNull();
      actionLogEntry.Status.ShouldNotBeNull();
      actionLogEntry.ActionName.ShouldNotBeNull();
      actionLogEntry.StateTypeName.ShouldNotBeNull();
    }
  }

  public static async Task RecordInterleavedStatesAndAnInitRow()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    SpanIngestDocument spanIngestDocument = new()
    {
      Spans =
      [
        Tagged
        (
          "CounterState.Initialized",
          "init",
          "CounterState",
          InspectorCapture.InitKind,
          InspectorCapture.SnapshotEventName,
          """{"count":0}"""
        ),
        Tagged
        (
          "OtherState.SetAction",
          "Set",
          "OtherState",
          "",
          InspectorCapture.SnapshotEventName,
          """{"name":"a"}"""
        ),
        Tagged
        (
          "CounterState.IncrementCountActionSet.Action",
          "IncrementCountActionSet.Action",
          "CounterState",
          "",
          InspectorCapture.DiffEventName,
          """{"count":5}"""
        )
      ]
    };

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      spanIngestDocument,
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    httpResponseMessage.EnsureSuccessStatusCode();

    InspectorLog inspectorLog = webApplicationFactory.Services.GetRequiredService<InspectorLog>();
    IReadOnlyList<ActionLogEntry> entries = inspectorLog.Snapshot();
    entries.Count.ShouldBe(3);
    entries[0].Kind.ShouldBe(InspectorCapture.InitKind);
    entries[0].ActionName.ShouldBe("init");
    entries[0].StateTypeName.ShouldBe("CounterState");
    entries[0].SnapshotKind.ShouldBe(InspectorCapture.SnapshotEventName);
    entries[1].StateTypeName.ShouldBe("OtherState");
    entries[1].Kind.ShouldBe("");
    entries[2].SnapshotKind.ShouldBe(InspectorCapture.DiffEventName);
    entries[2].SnapshotJson.ShouldBe("""{"count":5}""");

    inspectorLog.FoldCurrent().Single(foldedState => foldedState.StateTypeName == "CounterState").Json.ShouldBe("""{"count":5}""");
    inspectorLog.FoldThrough(entries[0].Sequence).ShouldHaveSingleItem().Json.ShouldBe("""{"count":0}""");
    inspectorLog.FoldCurrent().Single(foldedState => foldedState.StateTypeName == "OtherState").Json.ShouldBe("""{"name":"a"}""");
  }

  public static async Task RecordTwoInterleavedStoresAndFoldTheNewest()
  {
    const string prerenderStoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const string interactiveStoreId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    SpanIngestDocument spanIngestDocument = new()
    {
      Spans =
      [
        Tagged
        (
          "CounterState.Initialized",
          "init",
          "CounterState",
          InspectorCapture.InitKind,
          InspectorCapture.SnapshotEventName,
          """{"count":0}""",
          prerenderStoreId,
          InspectorCapture.PrerenderRender
        ),
        Tagged
        (
          "CounterState.Initialized",
          "init",
          "CounterState",
          InspectorCapture.InitKind,
          InspectorCapture.SnapshotEventName,
          """{"count":0}""",
          interactiveStoreId,
          InspectorCapture.InteractiveRender
        ),
        Tagged
        (
          "CounterState.IncrementCountActionSet.Action",
          "IncrementCountActionSet.Action",
          "CounterState",
          "",
          InspectorCapture.DiffEventName,
          """{"count":5}""",
          interactiveStoreId,
          InspectorCapture.InteractiveRender
        ),
        Tagged
        (
          "OtherState.SetAction",
          "Set",
          "OtherState",
          "",
          InspectorCapture.SnapshotEventName,
          """{"name":"a"}""",
          prerenderStoreId,
          InspectorCapture.PrerenderRender
        )
      ]
    };

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      spanIngestDocument,
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    httpResponseMessage.EnsureSuccessStatusCode();

    InspectorLog inspectorLog = webApplicationFactory.Services.GetRequiredService<InspectorLog>();
    IReadOnlyList<ActionLogEntry> entries = inspectorLog.Snapshot();
    entries.Count.ShouldBe(4);
    entries[0].StoreId.ShouldBe(prerenderStoreId);
    entries[0].Render.ShouldBe(InspectorCapture.PrerenderRender);
    entries[1].StoreId.ShouldBe(interactiveStoreId);
    entries[2].StoreId.ShouldBe(interactiveStoreId);
    entries[2].Render.ShouldBe(InspectorCapture.InteractiveRender);
    entries[3].StoreId.ShouldBe(prerenderStoreId);

    FoldedState foldedState = inspectorLog.FoldCurrent().ShouldHaveSingleItem();
    foldedState.StoreId.ShouldBe(interactiveStoreId);
    foldedState.Json.ShouldBe("""{"count":5}""");

    IReadOnlyList<FoldedState> prerenderFold = inspectorLog.FoldStore(prerenderStoreId);
    prerenderFold.Single(foldedState => foldedState.StateTypeName == "CounterState").Json.ShouldBe("""{"count":0}""");
    prerenderFold.Single(foldedState => foldedState.StateTypeName == "OtherState").Json.ShouldBe("""{"name":"a"}""");
  }

  public static async Task CapAndMarkAnOversizedSnapshot()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    SpanIngestItem spanIngestItem = AppSpan("Big");
    spanIngestItem.Events[0].Attributes[InspectorCapture.SnapshotJsonTagName] = new string('y', SpanIngestEndpoint.MaxSnapshotLength + 500);
    SpanIngestDocument spanIngestDocument = new() { Spans = [spanIngestItem] };

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      spanIngestDocument,
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    httpResponseMessage.EnsureSuccessStatusCode();

    ActionLogEntry actionLogEntry = webApplicationFactory.Services.GetRequiredService<InspectorLog>().Snapshot().Single();
    actionLogEntry.SnapshotJson!.Length.ShouldBe(SpanIngestEndpoint.MaxSnapshotLength);
    actionLogEntry.SnapshotTruncated.ShouldBeTrue();
  }

  public static async Task KeepALongAttributeKeyOnTheDetailModel()
  {
    const string longKey =
      "timewarp.state.attribute.with.a.deliberately.long.key.that.must.wrap.instead.of.overflowing.the.label.column";

    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    SpanIngestItem spanIngestItem = AppSpan("IncrementCountActionSet.Action");
    spanIngestItem.Attributes[longKey] = "kept";
    SpanIngestDocument spanIngestDocument = new() { Spans = [spanIngestItem] };

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      spanIngestDocument,
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    httpResponseMessage.EnsureSuccessStatusCode();

    ActionLogEntry actionLogEntry = webApplicationFactory.Services.GetRequiredService<InspectorLog>().Snapshot().Single();
    actionLogEntry.Attributes[longKey].ShouldBe("kept");
    actionLogEntry.Attributes[InspectorCapture.ActionTagName].ShouldBe("IncrementCountActionSet.Action");
    actionLogEntry.Attributes[InspectorCapture.StateTypeTagName].ShouldBe("CounterState");
  }

  private static SpanIngestItem Tagged
  (
    string name,
    string actionName,
    string stateTypeName,
    string kind,
    string eventName,
    string json,
    string storeId = "",
    string render = ""
  )
  {
    Dictionary<string, string> attributes = new()
    {
      [InspectorCapture.ActionTagName] = actionName,
      [InspectorCapture.StateTypeTagName] = stateTypeName,
      [InspectorCapture.KindTagName] = kind
    };
    if (storeId.Length > 0)
    {
      attributes[InspectorCapture.StoreTagName] = storeId;
    }

    if (render.Length > 0)
    {
      attributes[InspectorCapture.RenderTagName] = render;
    }

    return new SpanIngestItem
    {
      Name = name,
      Status = "Ok",
      Attributes = attributes,
      Events =
      [
        new SpanIngestEvent
        {
          Name = eventName,
          Attributes = new Dictionary<string, string>
          {
            [InspectorCapture.SnapshotJsonTagName] = json
          }
        }
      ]
    };
  }

  private static SpanIngestItem AppSpan(string actionName) =>
    new()
    {
      Name = "CounterState." + actionName,
      Status = "Ok",
      Attributes = new Dictionary<string, string>
      {
        [InspectorCapture.ActionTagName] = actionName,
        [InspectorCapture.StateTypeTagName] = "CounterState"
      },
      Events =
      [
        new SpanIngestEvent
        {
          Name = InspectorCapture.SnapshotEventName,
          Attributes = new Dictionary<string, string>
          {
            [InspectorCapture.SnapshotJsonTagName] = "{}"
          }
        }
      ]
    };

  private sealed class ChunkedContent(byte[] bytes) : HttpContent
  {
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
      stream.WriteAsync(bytes, 0, bytes.Length);

    protected override bool TryComputeLength(out long length)
    {
      length = 0;
      return false;
    }
  }
}
