#region Purpose
// Proves an initialized state emits state.snapshot when snapshots are on, and that the next change is a diff.
#endregion

#region Design
// Constructs InitializedStateSnapshotHandler beside TelemetryBehavior on one cache and RecordingStore.
// Skip cases assert FindState stays at zero: no listener, IncludeSnapshots off, or no JsonTypeInfo.
#endregion

namespace TimeWarp.State.Telemetry.Tests;

public class InitializedStateSnapshotHandler_Should
{
  public async Task Refresh_The_Snapshot_On_Explicit_Reload()
  {
    TelemetryTestState telemetryTestState = new() { Count = 1 };
    RecordingStore recordingStore = new(telemetryTestState);
    StateSnapshotCache stateSnapshotCache = new();
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, SnapshotOptions(), stateSnapshotCache);
    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    telemetryTestState.Count = 7;
    await initializedStateSnapshotHandler.Handle(new StateLoadedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities[1];
    recordedActivity.DisplayName.ShouldBe("TelemetryTestState.Loaded");
    TagValue(recordedActivity, "timewarp.state.state_full_name").ShouldBe(typeof(TelemetryTestState).FullName);
    TagValue(recordedActivity, "timewarp.state.action").ShouldBe("load");
    TagValue(recordedActivity, "timewarp.state.kind").ShouldBe("load");
    ActivityEvent activityEvent = recordedActivity.Events.ShouldHaveSingleItem();
    activityEvent.Name.ShouldBe("state.snapshot");
    EventJson(activityEvent).ShouldContain("\"count\":7");
  }

  public async Task Emit_Init_Snapshot_Then_Diff_On_The_Next_Change()
  {
    TelemetryTestState telemetryTestState = new() { Count = 1 };
    RecordingStore recordingStore = new(telemetryTestState);
    StateSnapshotCache stateSnapshotCache = new();
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = SnapshotOptions();
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, timeWarpStateTelemetryOptions, stateSnapshotCache);
    TelemetryBehavior<TelemetryTestState.IncrementAction, Unit> telemetryBehavior = Behavior
    (
      recordingStore,
      timeWarpStateTelemetryOptions,
      stateSnapshotCache
    );

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    telemetryTestState.Count = 2;
    await telemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    activityListenerHarness.Activities.Count.ShouldBe(2);
    RecordedActivity recordedActivity = activityListenerHarness.Activities[0];
    recordedActivity.DisplayName.ShouldBe("TelemetryTestState.Initialized");
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
    TagValue(recordedActivity, "timewarp.state.action").ShouldBe("init");
    TagValue(recordedActivity, "timewarp.state.state_type").ShouldBe("TelemetryTestState");
    TagValue(recordedActivity, "timewarp.state.state_full_name").ShouldBe(typeof(TelemetryTestState).FullName);
    TagValue(recordedActivity, "timewarp.state.kind").ShouldBe("init");
    TagValue(recordedActivity, "timewarp.state.store").ShouldBe(recordingStore.Guid.ToString("D"));
    ActivityEvent activityEvent = recordedActivity.Events.ShouldHaveSingleItem();
    activityEvent.Name.ShouldBe("state.snapshot");
    EventJson(activityEvent).ShouldContain("\"count\":1");

    ActivityEvent diffEventActivityEvent = activityListenerHarness.Activities[1].Events.ShouldHaveSingleItem();
    diffEventActivityEvent.Name.ShouldBe("state.diff");
    EventJson(diffEventActivityEvent).ShouldContain("\"count\":2");
    recordingStore.FindStateCallCount.ShouldBe(2);
  }

  public async Task Record_Removal_During_Initialization_Then_Snapshot_The_Recreated_State()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 1 });
    StateSnapshotCache stateSnapshotCache = new();
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = SnapshotOptions();
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, timeWarpStateTelemetryOptions, stateSnapshotCache);
    StateInitializedNotification stateInitializedNotification = new(typeof(TelemetryTestState));

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(stateInitializedNotification, CancellationToken.None);
    activityListenerHarness.Activities.Clear();

    recordingStore.CurrentState = null;
    await initializedStateSnapshotHandler.Handle(stateInitializedNotification, CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    recordedActivity.DisplayName.ShouldBe("TelemetryTestState.Initialized");
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
    ActivityEvent removalActivityEvent = recordedActivity.Events.ShouldHaveSingleItem();
    removalActivityEvent.Name.ShouldBe("state.removed");
    removalActivityEvent.Tags.ShouldHaveSingleItem().Key.ShouldBe("timewarp.state.state_full_name");
    removalActivityEvent.Tags.Single().Value.ShouldBe(typeof(TelemetryTestState).FullName);

    recordingStore.CurrentState = new TelemetryTestState { Count = 1 };
    await Behavior(recordingStore, timeWarpStateTelemetryOptions, stateSnapshotCache).Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    activityListenerHarness.Activities.Count.ShouldBe(2);
    ActivityEvent snapshotActivityEvent = activityListenerHarness.Activities[1].Events.ShouldHaveSingleItem();
    snapshotActivityEvent.Name.ShouldBe("state.snapshot");
    EventJson(snapshotActivityEvent).ShouldContain("\"count\":1");
  }

  public async Task Resolve_The_State_Type_Once_For_Initialization()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 1 });
    CountingJsonTypeInfoResolver countingJsonTypeInfoResolver = new();
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = SnapshotOptions();
    timeWarpStateTelemetryOptions.JsonSerializerOptions!.TypeInfoResolver = countingJsonTypeInfoResolver;
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, timeWarpStateTelemetryOptions, new StateSnapshotCache());

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    countingJsonTypeInfoResolver.StateLookups.ShouldBe(1);
    activityListenerHarness.Activities.ShouldHaveSingleItem().StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
  }

  public async Task Tag_Init_With_The_Render_Kind_When_The_Host_Supplies_One()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 1 });
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = new
    (
      NullLogger<InitializedStateSnapshotHandler>.Instance,
      recordingStore,
      SnapshotOptions(),
      timeWarpStateOptions: null,
      new StateSnapshotCache(),
      new FixedRenderKind(StateRenderKinds.Prerender)
    );

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    TagValue(recordedActivity, "timewarp.state.store").ShouldBe(recordingStore.Guid.ToString("D"));
    TagValue(recordedActivity, "timewarp.state.render").ShouldBe(StateRenderKinds.Prerender);
    TagValue(recordedActivity, "timewarp.state.kind").ShouldBe("init");
  }

  public async Task Truncate_The_Init_Snapshot_Past_MaxSnapshotChars()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 1 });
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = SnapshotOptions();
    timeWarpStateTelemetryOptions.MaxSnapshotChars = 8;
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, timeWarpStateTelemetryOptions, new StateSnapshotCache());

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
    ActivityEvent activityEvent = recordedActivity.Events.ShouldHaveSingleItem();
    activityEvent.Name.ShouldBe("state.snapshot");
    EventJson(activityEvent).ShouldContain("…(truncated)");
    activityEvent.Tags.Single(keyValuePair => keyValuePair.Key == "snapshot.truncated").Value.ShouldBe(true);
  }

  public async Task Set_Error_Status_When_Serialization_Fails()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 1 }) { ThrowOnFindState = true };
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, SnapshotOptions(), new StateSnapshotCache());

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Error);
    recordedActivity.Events.ShouldBeEmpty();
    TagValue(recordedActivity, "timewarp.state.snapshot_reason").ShouldBe("serialization_failed");
  }

  public async Task Skip_When_IncludeSnapshots_Is_False()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 0 });
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = SnapshotOptions();
    timeWarpStateTelemetryOptions.IncludeSnapshots = false;
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, timeWarpStateTelemetryOptions, new StateSnapshotCache());

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    TagValue(recordedActivity, "timewarp.state.snapshot_reason").ShouldBe("option_off");
    recordedActivity.Events.ShouldBeEmpty();
    recordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Skip_When_The_Resolver_Returns_No_Type_Info()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 0 });
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new()
    {
      IncludeSnapshots = true,
      JsonSerializerOptions = new JsonSerializerOptions
      {
        TypeInfoResolver = new EmptyJsonTypeInfoResolver()
      }
    };
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, timeWarpStateTelemetryOptions, new StateSnapshotCache());

    using ActivityListenerHarness activityListenerHarness = new();
    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    TagValue(recordedActivity, "timewarp.state.snapshot_reason").ShouldBe("no_type_info");
    recordedActivity.Events.ShouldBeEmpty();
    recordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Skip_When_No_Listener_Is_Attached()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 0 });
    InitializedStateSnapshotHandler initializedStateSnapshotHandler = Handler(recordingStore, SnapshotOptions(), new StateSnapshotCache());

    await initializedStateSnapshotHandler.Handle(new StateInitializedNotification(typeof(TelemetryTestState)), CancellationToken.None);

    recordingStore.FindStateCallCount.ShouldBe(0);
  }

  private static TimeWarpStateTelemetryOptions SnapshotOptions() =>
    new()
    {
      IncludeSnapshots = true,
      JsonSerializerOptions = new JsonSerializerOptions
      {
        TypeInfoResolver = TelemetryTestJsonContext.Default
      }
    };

  private static InitializedStateSnapshotHandler Handler
  (
    RecordingStore recordingStore,
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions,
    StateSnapshotCache stateSnapshotCache
  ) =>
    new
    (
      NullLogger<InitializedStateSnapshotHandler>.Instance,
      recordingStore,
      timeWarpStateTelemetryOptions,
      timeWarpStateOptions: null,
      stateSnapshotCache
    );

  private static TelemetryBehavior<TelemetryTestState.IncrementAction, Unit> Behavior
  (
    RecordingStore recordingStore,
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions,
    StateSnapshotCache stateSnapshotCache
  ) =>
    new
    (
      NullLogger<TelemetryBehavior<TelemetryTestState.IncrementAction, Unit>>.Instance,
      recordingStore,
      timeWarpStateTelemetryOptions,
      timeWarpStateOptions: null,
      stateSnapshotCache
    );

  private static object? TagValue(RecordedActivity recordedActivity, string key) =>
    recordedActivity.Tags.Single(keyValuePair => keyValuePair.Key == key).Value;

  private static string EventJson(ActivityEvent activityEvent) =>
    activityEvent.Tags.Single(keyValuePair => keyValuePair.Key == "snapshot.json").Value.ShouldBeOfType<string>();

  private sealed class FixedRenderKind(string name) : IStateRenderKind
  {
    public string? Name { get; } = name;

    public void Observe(bool isInteractive) { }
  }

  private sealed class CountingJsonTypeInfoResolver : IJsonTypeInfoResolver
  {
    public int StateLookups { get; private set; }

    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
    {
      if (type == typeof(TelemetryTestState))
      {
        StateLookups++;
      }

      return ((IJsonTypeInfoResolver)TelemetryTestJsonContext.Default).GetTypeInfo(type, options);
    }
  }

  private sealed class EmptyJsonTypeInfoResolver : IJsonTypeInfoResolver
  {
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) => null;
  }
}
