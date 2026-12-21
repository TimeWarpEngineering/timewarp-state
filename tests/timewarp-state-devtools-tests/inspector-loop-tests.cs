#region Purpose
// Proves the inspector shows inspected-app spans and hides its own actions.
#endregion

#region Design
// The host is the DevTools app. Ingest is the observation channel. UI actions go through this
// process's store and must not append a row. The DevTools assembly does not reference telemetry,
// and its clone registry does contain InspectorState: that registration belongs to this process.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class InspectorLoop_Should
{
  public static async Task ShowInspectedActionsAndHideItsOwn()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      AppSpan("IncrementCount", """{"Count":4}"""),
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    httpResponseMessage.EnsureSuccessStatusCode();
    (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);

    InspectorLog inspectorLog = webApplicationFactory.Services.GetRequiredService<InspectorLog>();
    inspectorLog.Snapshot().Count.ShouldBe(1);
    inspectorLog.Snapshot()[0].SnapshotJson.ShouldBe("""{"Count":4}""");

    using IServiceScope serviceScope = webApplicationFactory.Services.CreateScope();
    ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
    await sender.Send(new InspectorState.SetFilterActionSet.Action("count"));
    await sender.Send(new InspectorState.SelectEntryActionSet.Action(1));
    await sender.Send(new InspectorState.NoteDataChangedActionSet.Action());
    await sender.Send(new InspectorState.TogglePauseActionSet.Action());

    IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    InspectorState inspectorState = store.GetState<InspectorState>();
    inspectorState.Filter.ShouldBe("count");
    inspectorState.Paused.ShouldBeTrue();
    inspectorState.SelectedSequence.ShouldBe(1);
    Names(inspectorLog).ShouldBe(["IncrementCount"]);

    HttpResponseMessage whilePausedHttpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      AppSpan("IncrementCount", """{"Count":5}"""),
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    whilePausedHttpResponseMessage.EnsureSuccessStatusCode();
    Names(inspectorLog).ShouldBe(["IncrementCount"]);

    await sender.Send(new InspectorState.TogglePauseActionSet.Action());
    store.GetState<InspectorState>().Paused.ShouldBeFalse();
    Names(inspectorLog).ShouldBe(["IncrementCount", "IncrementCount"]);

    HttpResponseMessage inspectorSpanHttpResponseMessage = await httpClient.PostAsJsonAsync
    (
      "/ingest/spans",
      InspectorSpan(),
      SpanIngestJsonContext.Default.SpanIngestDocument
    );
    inspectorSpanHttpResponseMessage.EnsureSuccessStatusCode();
    (await inspectorSpanHttpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(0);
    Names(inspectorLog).ShouldBe(["IncrementCount", "IncrementCount"]);
    inspectorLog.Snapshot().ShouldAllBe(actionLogEntry => actionLogEntry.StateTypeName != InspectorCapture.InspectorStateTypeName);

    await sender.Send(new InspectorState.SelectStoreActionSet.Action("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
    store.GetState<InspectorState>().SelectedStoreId.ShouldBe("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    await sender.Send(new InspectorState.FollowDefaultStoreActionSet.Action());
    store.GetState<InspectorState>().SelectedStoreId.ShouldBeNull();
    await sender.Send(new InspectorState.SelectStoreActionSet.Action(""));
    store.GetState<InspectorState>().SelectedStoreId.ShouldBe("");

    await sender.Send(new InspectorState.ClearLogActionSet.Action());
    inspectorLog.Snapshot().ShouldBeEmpty();
    store.GetState<InspectorState>().SelectedSequence.ShouldBe(0);
    store.GetState<InspectorState>().SelectedStoreId.ShouldBeNull();
  }

  public static void RejectABodyThatIsNotTheDocument()
  {
    using WebApplicationFactory<Program> webApplicationFactory = new();
    HttpClient httpClient = webApplicationFactory.CreateClient();
    using StringContent stringContent = new("{", System.Text.Encoding.UTF8, "application/json");
    HttpResponseMessage httpResponseMessage = httpClient.PostAsync("/ingest/spans", stringContent).GetAwaiter().GetResult();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  public static void RegisterInspectorStateOnlyInTheDevToolsAssembly()
  {
    IState state = StateCloneRegistry.Clone(new InspectorState());
    state.ShouldBeOfType<InspectorState>();

    Assembly assembly = typeof(Program).Assembly;
    assembly.GetReferencedAssemblies()
      .Select(assemblyName => assemblyName.Name)
      .ShouldNotContain("TimeWarp.State.Telemetry");

    IReadOnlyList<string> methods = MethodNames(assembly.Location);
    methods.ShouldContain(name => name.Contains("InspectorState_SetFilterActionSet_Action", StringComparison.Ordinal));
    methods.ShouldContain(name => name.Contains("Clone_TimeWarp_State_DevTools_Features_Inspector_InspectorState", StringComparison.Ordinal));
  }

  public static async Task ToggleFromTheSharedPauseFlag()
  {
    await using WebApplicationFactory<Program> webApplicationFactory = new();
    InspectorLog inspectorLog = webApplicationFactory.Services.GetRequiredService<InspectorLog>();

    using IServiceScope serviceScope = webApplicationFactory.Services.CreateScope();
    using IServiceScope tabBServiceScope = webApplicationFactory.Services.CreateScope();
    ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
    ISender<ClientPipeline> senderBSender = tabBServiceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();

    await sender.Send(new InspectorState.TogglePauseActionSet.Action());
    inspectorLog.IsPaused.ShouldBeTrue();

    await senderBSender.Send(new InspectorState.TogglePauseActionSet.Action());
    inspectorLog.IsPaused.ShouldBeFalse();
    tabBServiceScope.ServiceProvider.GetRequiredService<IStore>().GetState<InspectorState>().Paused.ShouldBeFalse();
  }

  private static List<string> Names(InspectorLog inspectorLog) =>
    inspectorLog.Snapshot().Select(actionLogEntry => actionLogEntry.ActionName).ToList();

  private static SpanIngestDocument AppSpan(string actionName, string snapshotJson) =>
    new()
    {
      Spans =
      [
        new SpanIngestItem
        {
          Name = "CounterState." + actionName,
          Status = "Ok",
          DurationMilliseconds = 1.5,
          StartTimeUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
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
                [InspectorCapture.SnapshotJsonTagName] = snapshotJson
              }
            }
          ]
        }
      ]
    };

  private static SpanIngestDocument InspectorSpan() =>
    new()
    {
      Spans =
      [
        new SpanIngestItem
        {
          Name = "InspectorState.SetFilterActionSet.Action",
          Status = "Ok",
          Attributes = new Dictionary<string, string>
          {
            [InspectorCapture.ActionTagName] = "SetFilter",
            [InspectorCapture.StateTypeTagName] = InspectorCapture.InspectorStateTypeName
          }
        },
        new SpanIngestItem
        {
          Name = "CounterState.IncrementCount",
          Status = "Ok",
          Attributes = new Dictionary<string, string>
          {
            [InspectorCapture.ActionTagName] = "IncrementCount",
            [InspectorCapture.StateTypeTagName] = "CounterState",
            [InspectorCapture.InspectorTagName] = "true"
          }
        }
      ]
    };

  private static IReadOnlyList<string> MethodNames(string assemblyPath)
  {
    using FileStream fileStream = File.OpenRead(assemblyPath);
    using PEReader pePEReader = new(fileStream);
    MetadataReader metadataReader = pePEReader.GetMetadataReader();
    List<string> names = [];
    foreach (TypeDefinitionHandle typeDefinitionHandle in metadataReader.TypeDefinitions)
    {
      TypeDefinition typeDefinition = metadataReader.GetTypeDefinition(typeDefinitionHandle);
      foreach (MethodDefinitionHandle methodDefinitionHandle in typeDefinition.GetMethods())
      {
        names.Add(metadataReader.GetString(metadataReader.GetMethodDefinition(methodDefinitionHandle).Name));
      }
    }

    return names;
  }
}
