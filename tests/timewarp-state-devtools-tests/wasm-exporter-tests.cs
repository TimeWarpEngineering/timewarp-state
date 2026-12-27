#region Purpose
// Proves the browser exporter posts a store action to the inspector and stays quiet when opted out.
#endregion

#region Design
// The exporter listens on the calling thread and posts with SendAsync. The test uses an in-memory
// span endpoint so no socket is opened. A missing origin registers nothing. Outside Development,
// resolution does not call discovery. A down inspector is swallowed, and the flush task completes.
// A Microsoft.AspNetCore.Components activity is not posted, including one that carries State tags.
// A loopback collector (localhost, 127.0.0.1, ::1) resolves to null on a remote base address, from
// discovery or configuration, and no exporter is registered. Loopback on loopback and a remote
// collector on a remote origin still resolve.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class DevToolsWasmExporter_Should
{
  public static async Task PostAWasmStoreActionIntoTheInspector()
  {
    SpanIngestHandler spanIngestHandler = new();
    using DevToolsWasmExporter devToolsWasmExporter = new
    (
      SpanIngestHandler.EndpointUri,
      spanIngestHandler,
      TimeSpan.FromMilliseconds(15)
    );

    using ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
    using Activity activity = activitySource.StartActivity("WasmCounterState.IncrementCount")!;
    activity.ShouldNotBeNull();
    activity.SetTag(InspectorCapture.StateTypeTagName, "WasmCounterState");
    activity.SetTag(InspectorCapture.ActionTagName, "IncrementCount");
    activity.Stop();

    SpanIngestItem spanIngestItem = (await spanIngestHandler.ReceiveAsync()).Spans.ShouldHaveSingleItem();
    spanIngestItem.Attributes[InspectorCapture.StateTypeTagName].ShouldBe("WasmCounterState");
    spanIngestItem.Attributes[InspectorCapture.ActionTagName].ShouldBe("IncrementCount");
    spanIngestItem.Attributes[InspectorCapture.RuntimeTagName].ShouldBe(InspectorCapture.WasmRuntime);
  }

  public static async Task IgnoreAFrameworkComponentActivity()
  {
    SpanIngestHandler spanIngestHandler = new();
    using DevToolsWasmExporter devToolsWasmExporter = new
    (
      SpanIngestHandler.EndpointUri,
      spanIngestHandler,
      TimeSpan.FromMilliseconds(15)
    );

    using ActivityListener activityListener = new()
    {
      ShouldListenTo = static activitySource => string.Equals
      (
        activitySource.Name,
        "Microsoft.AspNetCore.Components",
        StringComparison.Ordinal
      ),
      Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
    };
    ActivitySource.AddActivityListener(activityListener);

    using ActivitySource activitySource = new("Microsoft.AspNetCore.Components");
    using Activity? activity = activitySource.StartActivity("Microsoft.AspNetCore.Components.HandleEvent");
    activity.ShouldNotBeNull();
    activity.SetTag(InspectorCapture.StateTypeTagName, "FrameworkComponents");
    activity.SetTag(InspectorCapture.ActionTagName, "HandleEvent");
    activity.Stop();

    using ActivitySource stateSourceActivitySource = new(InspectorCapture.ActivitySourceName);
    using Activity? stateActivity = stateSourceActivitySource.StartActivity("WasmCounterState.IncrementCount");
    stateActivity.ShouldNotBeNull();
    stateActivity.SetTag(InspectorCapture.StateTypeTagName, "WasmCounterState");
    stateActivity.SetTag(InspectorCapture.ActionTagName, "IncrementCount");
    stateActivity.Stop();

    SpanIngestItem spanIngestItem = (await spanIngestHandler.ReceiveAsync()).Spans.ShouldHaveSingleItem();
    spanIngestItem.Attributes[InspectorCapture.StateTypeTagName].ShouldBe("WasmCounterState");
    spanIngestItem.Attributes[InspectorCapture.ActionTagName].ShouldBe("IncrementCount");
    spanIngestItem.Attributes[InspectorCapture.RuntimeTagName].ShouldBe(InspectorCapture.WasmRuntime);
  }

  public static async Task ReportOneConsoleFailureAndRecoveryAcrossRepeatedRefusals()
  {
    TimeWarp.Terminal.ITerminal previousTerminal = TimeWarp.Terminal.Terminal.Instance;
    TimeWarp.Terminal.TestTerminal testTerminal = new();
    try
    {
      TimeWarp.Terminal.Terminal.Instance = testTerminal;
      using RecoveringHandler recoveringHandler = new();
      using DevToolsWasmExporter devToolsWasmExporter = new(SpanIngestHandler.EndpointUri, recoveringHandler, TimeSpan.Zero);
      using ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
      for (int index = 0; index < 4; index++)
      {
        using Activity activity = activitySource.StartActivity("CounterState.Go")!;
        activity.SetTag(InspectorCapture.StateTypeTagName, "CounterState");
        activity.SetTag(InspectorCapture.ActionTagName, "Go");
        activity.Stop();
        await recoveringHandler.PostedSemaphoreSlim.WaitAsync().WaitAsync(TimeSpan.FromSeconds(2));
      }

      devToolsWasmExporter.Dispose();
      await devToolsWasmExporter.FlushTask.WaitAsync(TimeSpan.FromSeconds(2));
      testTerminal.ErrorOutput.Split("failed.").Length.ShouldBe(2);
      testTerminal.ErrorOutput.ShouldContain("HTTP 503");
      testTerminal.Output.Split("recovered.").Length.ShouldBe(2);
    }
    finally
    {
      TimeWarp.Terminal.Terminal.Instance = previousTerminal;
    }
  }

  public static async Task SwallowADownInspector()
  {
    using ThrowingHandler throwingHandler = new();
    using DevToolsWasmExporter devToolsWasmExporter = new
    (
      new Uri("http://127.0.0.1:9/ingest/spans"),
      throwingHandler,
      TimeSpan.FromMilliseconds(15)
    );
    using ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
    using Activity activity = activitySource.StartActivity("CounterState.Go")!;
    activity.ShouldNotBeNull();
    activity.SetTag(InspectorCapture.StateTypeTagName, "CounterState");
    activity.SetTag(InspectorCapture.ActionTagName, "Go");
    activity.Stop();

    for (int attempt = 0; attempt < 50 && throwingHandler.Calls == 0; attempt++)
    {
      await Task.Delay(20);
    }

    throwingHandler.Calls.ShouldBeGreaterThan(0);
    devToolsWasmExporter.Dispose();
    await devToolsWasmExporter.FlushTask.WaitAsync(TimeSpan.FromSeconds(2));
    devToolsWasmExporter.FlushTask.IsCompletedSuccessfully.ShouldBeTrue();
  }

  public static void RegisterNothingWhenTheEndpointIsBlankOrNotAnOrigin()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddTimeWarpStateDevToolsWasmExporter(null);
    serviceCollection.AddTimeWarpStateDevToolsWasmExporter("  ");
    serviceCollection.AddTimeWarpStateDevToolsWasmExporter("not a uri");
    serviceCollection.AddTimeWarpStateDevToolsWasmExporter("ftp://localhost");
    serviceCollection.Any(serviceDescriptor => serviceDescriptor.ServiceType == typeof(DevToolsWasmExporter)).ShouldBeFalse();
  }

  public static void RegisterWhenTheEndpointIsAnOrigin()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddTimeWarpStateDevToolsWasmExporter("http://localhost:5288/ignored");
    ServiceDescriptor serviceDescriptor = serviceCollection.ShouldHaveSingleItem();
    serviceDescriptor.ServiceType.ShouldBe(typeof(DevToolsWasmExporter));
    DevToolsWasmExporter devToolsWasmExporter = serviceDescriptor.ImplementationInstance.ShouldBeOfType<DevToolsWasmExporter>();
    devToolsWasmExporter.Dispose();
  }

  public static async Task SkipDiscoveryOutsideDevelopment()
  {
    RecordingHandler recordingHandler = new();
    string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
    (
      isDevelopment: false,
      configuredEndpoint: "http://localhost:5288",
      baseAddress: "http://localhost:5086",
      httpMessageHandler: recordingHandler
    );
    endpoint.ShouldBeNull();
    recordingHandler.Calls.ShouldBe(0);
  }

  public static async Task IgnoreABadConfiguredOriginWithoutDiscovery()
  {
    RecordingHandler recordingHandler = new();
    string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
    (
      isDevelopment: true,
      configuredEndpoint: "not a uri",
      baseAddress: "http://localhost:5086/",
      httpMessageHandler: recordingHandler
    );
    endpoint.ShouldBeNull();
    recordingHandler.Calls.ShouldBe(0);
  }

  public static async Task PreferConfigurationOverTheEnvironmentAndDiscovery()
  {
    RecordingHandler recordingHandler = new();
    await WithEndpoint("http://from-env.example", async () =>
    {
      string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
      (
        isDevelopment: true,
        configuredEndpoint: "https://configured.example/path",
        baseAddress: "http://localhost:5086/",
        httpMessageHandler: recordingHandler
      );
      endpoint.ShouldBe("https://configured.example");
      recordingHandler.Calls.ShouldBe(0);
    });
  }

  public static async Task DiscoverWhenConfigurationAndEnvironmentAreBlank()
  {
    RecordingHandler recordingHandler = new()
    {
      Body = """{"endpoint":"http://127.0.0.1:5288/"}"""
    };
    await WithEndpoint(null, async () =>
    {
      string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
      (
        isDevelopment: true,
        configuredEndpoint: "  ",
        baseAddress: "http://localhost:5086/",
        httpMessageHandler: recordingHandler
      );
      endpoint.ShouldBe("http://127.0.0.1:5288");
      recordingHandler.Calls.ShouldBe(1);
      recordingHandler.RequestUri.ShouldBe(new Uri("http://localhost:5086/_timewarp/state-devtools"));
    });
  }

  public static async Task DiscoverUnderANonRootBaseAddress()
  {
    RecordingHandler recordingHandler = new()
    {
      Body = """{"endpoint":"http://127.0.0.1:5288/"}"""
    };
    await WithEndpoint(null, async () =>
    {
      string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
      (
        isDevelopment: true,
        configuredEndpoint: "  ",
        baseAddress: "http://localhost:5086/app",
        httpMessageHandler: recordingHandler
      );
      endpoint.ShouldBe("http://127.0.0.1:5288");
      recordingHandler.Calls.ShouldBe(1);
      recordingHandler.RequestUri.ShouldBe(new Uri("http://localhost:5086/app/_timewarp/state-devtools"));
    });
  }

  public static async Task RegisterNoExporterForADiscoveredLoopbackCollectorOnARemoteOrigin()
  {
    string[] loopbackCollectors = ["http://localhost:46617", "http://127.0.0.1:46617", "http://[::1]:46617"];
    foreach (string loopbackCollector in loopbackCollectors)
    {
      RecordingHandler recordingHandler = new()
      {
        Body = $$"""{"endpoint":"{{loopbackCollector}}"}"""
      };
      await WithEndpoint(null, async () =>
      {
        string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
        (
          isDevelopment: true,
          configuredEndpoint: null,
          baseAddress: "https://arch.timewarp.work/",
          httpMessageHandler: recordingHandler
        );
        endpoint.ShouldBeNull(loopbackCollector);
        recordingHandler.Calls.ShouldBe(1);
        ServiceCollection serviceCollection = new();
        serviceCollection.AddTimeWarpStateDevToolsWasmExporter(endpoint);
        serviceCollection.Any(serviceDescriptor => serviceDescriptor.ServiceType == typeof(DevToolsWasmExporter)).ShouldBeFalse();
      });
    }
  }

  public static async Task IgnoreAConfiguredLoopbackCollectorOnARemoteOrigin()
  {
    string[] loopbackCollectors = ["http://localhost:46617", "http://127.0.0.1:46617", "http://[::1]:46617"];
    foreach (string loopbackCollector in loopbackCollectors)
    {
      string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
      (
        isDevelopment: true,
        configuredEndpoint: loopbackCollector,
        baseAddress: "https://arch.timewarp.work/",
        httpMessageHandler: new RecordingHandler()
      );
      endpoint.ShouldBeNull(loopbackCollector);
    }
  }

  public static async Task KeepALoopbackCollectorOnALoopbackOrigin()
  {
    string[] loopbackOrigins = ["http://localhost:5086/", "http://127.0.0.1:5086/", "http://[::1]:5086/"];
    foreach (string loopbackOrigin in loopbackOrigins)
    {
      RecordingHandler recordingHandler = new()
      {
        Body = """{"endpoint":"http://[::1]:46617"}"""
      };
      await WithEndpoint(null, async () =>
      {
        string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
        (
          isDevelopment: true,
          configuredEndpoint: null,
          baseAddress: loopbackOrigin,
          httpMessageHandler: recordingHandler
        );
        endpoint.ShouldBe("http://[::1]:46617", loopbackOrigin);
      });
    }
  }

  public static async Task KeepARemoteCollectorOnARemoteOrigin()
  {
    RecordingHandler recordingHandler = new()
    {
      Body = """{"endpoint":"https://collector.timewarp.work/"}"""
    };
    await WithEndpoint(null, async () =>
    {
      string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
      (
        isDevelopment: true,
        configuredEndpoint: null,
        baseAddress: "https://arch.timewarp.work/",
        httpMessageHandler: recordingHandler
      );
      endpoint.ShouldBe("https://collector.timewarp.work");
    });
  }

  public static async Task ResolveNothingWhenNoEndpointIsAdvertisedOnARemoteOrigin()
  {
    RecordingHandler recordingHandler = new()
    {
      Body = "{}"
    };
    await WithEndpoint(null, async () =>
    {
      string? endpoint = await TimeWarpStateDevToolsWasm.ResolveEndpointAsync
      (
        isDevelopment: true,
        configuredEndpoint: null,
        baseAddress: "https://arch.timewarp.work/",
        httpMessageHandler: recordingHandler
      );
      endpoint.ShouldBeNull();
      recordingHandler.Calls.ShouldBe(1);
    });
  }

  public static void ShareTheIngestUriTheDiscoveryPathAndTheEndpointVariable()
  {
    Uri uri = new("http://localhost:5288");
    TimeWarpStateDevToolsWasm.IngestUri(uri).ShouldBe(TimeWarpStateDevToolsExport.IngestUri(uri));
    TimeWarpStateDevToolsWasm.DiscoveryPath.ShouldBe(TimeWarpStateDevToolsClientConfigEndpoint.Path);
    TimeWarpStateDevToolsWasm.EndpointEnvironmentVariable
      .ShouldBe(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
  }

  private static async Task WithEndpoint(string? value, Func<Task> action)
  {
    string? previous = Environment.GetEnvironmentVariable(TimeWarpStateDevToolsWasm.EndpointEnvironmentVariable);
    try
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsWasm.EndpointEnvironmentVariable, value);
      await action();
    }
    finally
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsWasm.EndpointEnvironmentVariable, previous);
    }
  }

  private sealed class RecordingHandler : HttpMessageHandler
  {
    public int Calls { get; private set; }

    public Uri? RequestUri { get; private set; }

    public string Body { get; set; } = """{"endpoint":"http://localhost:5288"}""";

    protected override Task<HttpResponseMessage> SendAsync
    (
      HttpRequestMessage request,
      CancellationToken cancellationToken
    )
    {
      Calls++;
      RequestUri = request.RequestUri;
      HttpResponseMessage httpResponseMessage = new(HttpStatusCode.OK)
      {
        Content = new StringContent(Body, Encoding.UTF8, "application/json")
      };
      return Task.FromResult(httpResponseMessage);
    }
  }

  private sealed class RecoveringHandler : HttpMessageHandler
  {
    public SemaphoreSlim PostedSemaphoreSlim { get; } = new(0);
    private int Calls;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      HttpStatusCode httpStatusCode = ++Calls <= 2 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
      PostedSemaphoreSlim.Release();
      return Task.FromResult(new HttpResponseMessage(httpStatusCode));
    }

    protected override void Dispose(bool disposing)
    {
      if (disposing)
      {
        PostedSemaphoreSlim.Dispose();
      }

      base.Dispose(disposing);
    }
  }

  private sealed class ThrowingHandler : HttpMessageHandler
  {
    private int calls;

    public int Calls => Volatile.Read(ref calls);

    protected override Task<HttpResponseMessage> SendAsync
    (
      HttpRequestMessage request,
      CancellationToken cancellationToken
    )
    {
      Interlocked.Increment(ref calls);
      throw new HttpRequestException("inspector down");
    }
  }
}
