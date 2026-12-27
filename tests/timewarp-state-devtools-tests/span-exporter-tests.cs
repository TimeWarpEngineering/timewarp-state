#region Purpose
// Proves the exporter copies inspected-app activities including states named InspectorState.
#endregion

#region Design
// BuildItem and ExportActivities are the channel before HTTP ingest. A down inspector returns
// Failure and does not throw, so the inspected app keeps running. The endpoint variable gates
// registration: unset is a no-op, a non-URI throws.

// The listener and source must outlive the activity's tags. The caller disposes the activity,
// which does not dispose these. Keep them rooted on the activity via a custom property bag
// by disposing them when the activity is disposed through a wrapper. Callers use `using Activity`,
// so dispose the listener and source when the activity is stopped: they are only needed to create it.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class DevToolsSpanExporter_Should
{
  public static void ExportATimeWarpStateActivity()
  {
    using Activity activity = StartActivity("CounterState", "IncrementCount");
    SpanIngestItem? spanIngestItem = DevToolsSpanExporter.BuildItem(activity);
    spanIngestItem.ShouldNotBeNull();
    spanIngestItem.Attributes[InspectorCapture.StateTypeTagName].ShouldBe("CounterState");
    spanIngestItem.Attributes[InspectorCapture.ActionTagName].ShouldBe("IncrementCount");
    spanIngestItem.Attributes[InspectorCapture.RuntimeTagName].ShouldBe(InspectorCapture.ServerRuntime);
  }

  public static void KeepAnExistingRuntimeTag()
  {
    using Activity activity = StartActivity("CounterState", "IncrementCount", runtime: "custom");
    SpanIngestItem? spanIngestItem = DevToolsSpanExporter.BuildItem(activity);
    spanIngestItem.ShouldNotBeNull();
    spanIngestItem.Attributes[InspectorCapture.RuntimeTagName].ShouldBe("custom");
  }

  public static void CopyStoreAndRenderTagsOntoTheIngestItem()
  {
    const string storeId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    using Activity activity = StartActivity
    (
      "CounterState",
      "IncrementCount",
      storeId: storeId,
      render: InspectorCapture.InteractiveRender
    );
    SpanIngestItem? spanIngestItem = DevToolsSpanExporter.BuildItem(activity);
    spanIngestItem.ShouldNotBeNull();
    spanIngestItem.Attributes[InspectorCapture.StoreTagName].ShouldBe(storeId);
    spanIngestItem.Attributes[InspectorCapture.RenderTagName].ShouldBe(InspectorCapture.InteractiveRender);
  }

  public static void KeepInspectorStateAndItsSnapshotReason()
  {
    using Activity activity = StartActivity("InspectorState", "SetFilter");
    activity.SetTag(InspectorCapture.StateFullNameTagName, "App.InspectorState");
    activity.SetTag(InspectorCapture.SnapshotReasonTagName, InspectorCapture.SnapshotUnchanged);
    SpanIngestItem? spanIngestItem = DevToolsSpanExporter.BuildItem(activity);
    spanIngestItem.ShouldNotBeNull();
    spanIngestItem.Attributes[InspectorCapture.StateFullNameTagName].ShouldBe("App.InspectorState");
    spanIngestItem.Attributes[InspectorCapture.SnapshotReasonTagName].ShouldBe("unchanged");
  }

  public static void IgnoreOtherActivitySources()
  {
    using ActivityListener activityListener = Listen("Other.Source");
    using ActivitySource activitySource = new("Other.Source");
    using Activity? activity = activitySource.StartActivity("Other");
    activity.ShouldNotBeNull();
    DevToolsSpanExporter.BuildItem(activity).ShouldBeNull();
  }

  public static void IgnoreNativeFrameworkActivitySources()
  {
    string[] sourceNames =
    [
      "Microsoft.AspNetCore",
      "Microsoft.AspNetCore.Components",
      "Microsoft.AspNetCore.Components.Server.Circuits",
      "Microsoft.AspNetCore.SignalR.Server"
    ];

    foreach (string sourceName in sourceNames)
    {
      using ActivityListener activityListener = Listen(sourceName);
      using ActivitySource activitySource = new(sourceName);
      using Activity? activity = activitySource.StartActivity("Framework");
      activity.ShouldNotBeNull();
      activity.SetTag(InspectorCapture.StateTypeTagName, "CounterState");
      activity.SetTag(InspectorCapture.ActionTagName, "IncrementCount");
      DevToolsSpanExporter.BuildItem(activity).ShouldBeNull();
    }
  }

  public static void PostBothStateNames()
  {
    using HttpListener httpListener = new();
    int port = FreePort();
    httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
    httpListener.Start();

    using Activity activity = StartActivity("CounterState", "IncrementCount");
    using Activity inspectorActivity = StartActivity("InspectorState", "SetFilter");
    DevToolsSpanExporter devToolsSpanExporter = new(new Uri($"http://127.0.0.1:{port}/ingest/spans"));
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
      ExportResult exportResult = devToolsSpanExporter.ExportActivities([activity, inspectorActivity]);
      exportResult.ShouldBe(ExportResult.Success);
      serve.Wait(TimeSpan.FromSeconds(5)).ShouldBeTrue();
      body.ShouldContain("CounterState");
      body.ShouldContain("InspectorState");
      JsonSerializer.Deserialize(body, SpanIngestJsonContext.Default.SpanIngestDocument)!.SchemaVersion
        .ShouldBe(IngestSchema.CurrentVersion);
    }
    finally
    {
      devToolsSpanExporter.Dispose();
      httpListener.Stop();
    }
  }

  public static void ReturnFailureWhenTheInspectorIsDown()
  {
    using Activity activity = StartActivity("CounterState", "IncrementCount");
    using DevToolsSpanExporter devToolsSpanExporter = new(new Uri($"http://127.0.0.1:{FreePort()}/ingest/spans"));
    ExportResult exportResult = devToolsSpanExporter.ExportActivities([activity]);
    exportResult.ShouldBe(ExportResult.Failure);
  }

  public static void DrainQueuedSpansSilentlyWhenTheViewerHasStopped()
  {
    Uri endpointUri = new($"http://127.0.0.1:{FreePort()}/ingest/spans");
    using StringWriter stringWriter = new();
    using TextWriterTraceListener textWriterTraceListener = new(stringWriter);
    Trace.Listeners.Add(textWriterTraceListener);
    try
    {
      using TracerProvider tracerProvider = Sdk.CreateTracerProviderBuilder()
        .AddSource(InspectorCapture.ActivitySourceName)
        .AddProcessor(new DevToolsBatchProcessor(new DevToolsSpanExporter(endpointUri), scheduledDelayMilliseconds: 60000))
        .Build()!;
      using ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
      using Activity activity = activitySource.StartActivity("CounterState.Go")!;
      activity.SetTag(InspectorCapture.StateTypeTagName, "CounterState");
      activity.SetTag(InspectorCapture.ActionTagName, "Go");
      activity.Stop();
      tracerProvider.Shutdown().ShouldBeTrue();
      stringWriter.ToString().ShouldNotContain(endpointUri.AbsoluteUri);
    }
    finally
    {
      Trace.Listeners.Remove(textWriterTraceListener);
    }
  }

  public static void SkipRegistrationWhenTheEndpointIsUnset()
  {
    WithEndpoint(null, () =>
    {
      using TracerProvider? tracerProvider = OpenTelemetry.Sdk.CreateTracerProviderBuilder()
        .AddTimeWarpStateDevToolsExporter()
        .Build();
      tracerProvider.ShouldNotBeNull();
    });
  }

  public static void RejectAnEndpointWithoutAnHttpScheme()
  {
    WithEndpoint("localhost:5288", () =>
    {
      Should.Throw<InvalidOperationException>
      (
        () => OpenTelemetry.Sdk.CreateTracerProviderBuilder().AddTimeWarpStateDevToolsExporter()
      );
    });
  }

  public static void RejectANonAbsoluteEndpoint()
  {
    WithEndpoint("not a uri", () =>
    {
      Should.Throw<InvalidOperationException>
      (
        () => OpenTelemetry.Sdk.CreateTracerProviderBuilder().AddTimeWarpStateDevToolsExporter()
      );
    });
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

  private static Activity StartActivity
  (
    string stateTypeName,
    string actionName,
    string? storeId = null,
    string? render = null,
    string? runtime = null
  )
  {
    ActivityListener activityListener = Listen(InspectorCapture.ActivitySourceName);
    ActivitySource activitySource = new(InspectorCapture.ActivitySourceName);
    Activity? activity = activitySource.StartActivity("App.Action");
    activity.ShouldNotBeNull();
    activity.SetTag(InspectorCapture.StateTypeTagName, stateTypeName);
    activity.SetTag(InspectorCapture.ActionTagName, actionName);
    if (storeId is not null)
    {
      activity.SetTag(InspectorCapture.StoreTagName, storeId);
    }

    if (render is not null)
    {
      activity.SetTag(InspectorCapture.RenderTagName, render);
    }

    if (runtime is not null)
    {
      activity.SetTag(InspectorCapture.RuntimeTagName, runtime);
    }

    activity.Stop();
    activityListener.Dispose();
    activitySource.Dispose();
    return activity;
  }

  private static ActivityListener Listen(string sourceName)
  {
    ActivityListener activityListener = new()
    {
      ShouldListenTo = activitySource => activitySource.Name == sourceName,
      Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
    };
    ActivitySource.AddActivityListener(activityListener);
    return activityListener;
  }

  private static int FreePort()
  {
    using Socket socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
    return ((IPEndPoint)socket.LocalEndPoint!).Port;
  }
}
