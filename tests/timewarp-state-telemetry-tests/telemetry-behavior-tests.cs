#region Purpose
// Proves TelemetryBehavior emits nested action names, Error inside a swallowing transaction,
// weave order 350, and snapshots that compare full JSON then truncate the event payload.
#endregion

#region Design
// Constructs TelemetryBehavior directly with a RecordingStore and an ActivityListenerHarness; no host. Snapshot tests
// use TelemetryTestJsonContext as the TypeInfoResolver, and an empty resolver covers the unsupported-state path.

// StateTransactionBehavior restores state and returns default without rethrow.
#endregion

namespace TelemetryBehaviorTests;

public class Should_
{
  public async Task Invoke_Next_Without_GetState_When_No_Listener_Is_Attached()
  {
    Harness harness = CreateHarness();
    bool nextCalled = false;

    Unit unit = await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) =>
      {
        nextCalled = true;
        return new ValueTask<Unit>(Unit.Value);
      },
      CancellationToken.None
    );

    nextCalled.ShouldBeTrue();
    unit.ShouldBe(Unit.Value);
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Emit_Activity_With_Action_And_State_Tags_On_Success()
  {
    Harness harness = CreateHarness();
    using ActivityListenerHarness activityListenerHarness = new();

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    activityListenerHarness.Activities.Count.ShouldBe(1);
    RecordedActivity recordedActivity = activityListenerHarness.Activities[0];
    recordedActivity.DisplayName.ShouldBe("TelemetryTestState.IncrementAction");
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
    TagValue(recordedActivity, "timewarp.state.action").ShouldBe("IncrementAction");
    TagValue(recordedActivity, "timewarp.state.state_type").ShouldBe("TelemetryTestState");
    TagValue(recordedActivity, "timewarp.state.state_full_name").ShouldBe(typeof(TelemetryTestState).FullName);
    TagValue(recordedActivity, "timewarp.state.store").ShouldBe(harness.StoreRecordingStore.Guid.ToString("D"));
    recordedActivity.Tags.Any(keyValuePair => keyValuePair.Key == "timewarp.state.render").ShouldBeFalse();
    recordedActivity.Events.ShouldBeEmpty();
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Emit_Nested_ActionSet_Display_Name()
  {
    Harness harness = CreateHarness();
    using ActivityListenerHarness activityListenerHarness = new();

    TelemetryBehavior<TelemetryTestState.IncrementCountActionSet.Action, Unit> telemetryBehavior = new
    (
      NullLogger<TelemetryBehavior<TelemetryTestState.IncrementCountActionSet.Action, Unit>>.Instance,
      harness.StoreRecordingStore,
      timeWarpStateTelemetryOptions: null,
      timeWarpStateOptions: null,
      stateSnapshotCache: null
    );

    await telemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementCountActionSet.Action(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    recordedActivity.DisplayName.ShouldBe("TelemetryTestState.IncrementCountActionSet.Action");
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
    TagValue(recordedActivity, "timewarp.state.action").ShouldBe("IncrementCountActionSet.Action");
    TagValue(recordedActivity, "timewarp.state.state_type").ShouldBe("TelemetryTestState");
    TagValue(recordedActivity, "timewarp.state.state_full_name").ShouldBe(typeof(TelemetryTestState).FullName);
  }

  public async Task Tag_Each_Store_And_The_Render_Kind_The_Host_Supplies()
  {
    RecordingStore recordingStore = new(new TelemetryTestState { Count = 1 });
    RecordingStore interactiveStoreRecordingStore = new(new TelemetryTestState { Count = 1 });
    using ActivityListenerHarness activityListenerHarness = new();

    await Dispatch(recordingStore, new FixedRenderKind(StateRenderKinds.Prerender));
    await Dispatch(interactiveStoreRecordingStore, new FixedRenderKind(StateRenderKinds.Interactive));

    activityListenerHarness.Activities.Count.ShouldBe(2);
    TagValue(activityListenerHarness.Activities[0], "timewarp.state.store")
      .ShouldBe(recordingStore.Guid.ToString("D"));
    TagValue(activityListenerHarness.Activities[0], "timewarp.state.render")
      .ShouldBe(StateRenderKinds.Prerender);
    TagValue(activityListenerHarness.Activities[1], "timewarp.state.store")
      .ShouldBe(interactiveStoreRecordingStore.Guid.ToString("D"));
    TagValue(activityListenerHarness.Activities[1], "timewarp.state.render")
      .ShouldBe(StateRenderKinds.Interactive);
    recordingStore.Guid.ShouldNotBe(interactiveStoreRecordingStore.Guid);
  }

  public async Task Set_Error_Status_And_Rethrow_When_Handler_Throws()
  {
    Harness harness = CreateHarness();
    using ActivityListenerHarness activityListenerHarness = new();
    InvalidOperationException invalidOperationException = new("handler failed");

    InvalidOperationException exceptionInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await harness.ThrowBehaviorTelemetryBehavior.Handle
      (
        new TelemetryTestState.ThrowAction(),
        (_, _) => new ValueTask<Unit>(Task.FromException<Unit>(invalidOperationException)),
        CancellationToken.None
      )
    );

    exceptionInvalidOperationException.ShouldBeSameAs(invalidOperationException);
    activityListenerHarness.Activities.Count.ShouldBe(1);
    RecordedActivity recordedActivity = activityListenerHarness.Activities[0];
    recordedActivity.DisplayName.ShouldBe("TelemetryTestState.ThrowAction");
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Error);
    recordedActivity.StatusDescription.ShouldBe("handler failed");
    recordedActivity.HasExceptionEvent.ShouldBeTrue();
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Record_Error_When_Transaction_Swallows_Handler_Exception()
  {
    Harness harness = CreateHarness();
    using ActivityListenerHarness activityListenerHarness = new();
    InvalidOperationException invalidOperationException = new("handler failed");

    try
    {
      await harness.ThrowBehaviorTelemetryBehavior.Handle
      (
        new TelemetryTestState.ThrowAction(),
        (_, _) => new ValueTask<Unit>(Task.FromException<Unit>(invalidOperationException)),
        CancellationToken.None
      );
    }
    catch (Exception)
    {
    }

    activityListenerHarness.Activities.Count.ShouldBe(1);
    RecordedActivity recordedActivity = activityListenerHarness.Activities[0];
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Error);
    recordedActivity.StatusDescription.ShouldBe("handler failed");
    recordedActivity.HasExceptionEvent.ShouldBeTrue();
  }

  public void Weave_Telemetry_Inside_State_Transaction_At_Order_350()
  {
    CustomAttributeData mediatorBehaviorAttributeCustomAttributeData = typeof(TimeWarp.State.Telemetry.AssemblyMarker).Assembly.CustomAttributes.Single
    (
      customAttributeData =>
        customAttributeData.AttributeType == typeof(MediatorBehaviorAttribute)
        && customAttributeData.ConstructorArguments.Count >= 2
        && customAttributeData.ConstructorArguments[0].Value is Type behaviorType
        && behaviorType == typeof(TelemetryBehavior<,>)
    );

    mediatorBehaviorAttributeCustomAttributeData.ConstructorArguments[1].Value.ShouldBe(350);
  }

  public async Task Skip_GetState_When_Listener_Is_Attached_But_Span_Is_Not_Sampled()
  {
    Harness harness = CreateHarness(includeSnapshots: true);
    using ActivityListenerHarness activityListenerHarness = new(ActivitySamplingResult.None);

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    activityListenerHarness.Activities.ShouldBeEmpty();
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Emit_Snapshot_Then_Diff_Through_Caller_JsonTypeInfo()
  {
    Harness harness = CreateHarness(includeSnapshots: true);
    using ActivityListenerHarness activityListenerHarness = new();

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeOfType<TelemetryTestState>().Count = 2;

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    activityListenerHarness.Activities.Count.ShouldBe(3);
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(3);

    ActivityEvent activityEvent = activityListenerHarness.Activities[0].Events.ShouldHaveSingleItem();
    activityEvent.Name.ShouldBe("state.snapshot");
    EventJson(activityEvent).ShouldContain("\"count\":1");
    EventTag(activityEvent, "snapshot.truncated").ShouldBe(false);

    ActivityEvent diffEventActivityEvent = activityListenerHarness.Activities[1].Events.ShouldHaveSingleItem();
    diffEventActivityEvent.Name.ShouldBe("state.diff");
    EventJson(diffEventActivityEvent).ShouldContain("\"count\":2");
    EventTag(diffEventActivityEvent, "snapshot.truncated").ShouldBe(false);

    activityListenerHarness.Activities[2].Events.ShouldBeEmpty();
    TagValue(activityListenerHarness.Activities[2], "timewarp.state.snapshot_reason").ShouldBe("unchanged");
  }

  public async Task Record_Removal_And_Start_A_Fresh_Snapshot_After_Recreation()
  {
    Harness harness = CreateHarness(includeSnapshots: true);
    using ActivityListenerHarness activityListenerHarness = new();
    ValueTask<Unit> DispatchAction() => harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    await DispatchAction();
    harness.StoreRecordingStore.RemoveState<TelemetryTestState>();
    await DispatchAction();
    harness.StoreRecordingStore.CurrentState.ShouldBeNull();
    harness.StoreRecordingStore.SetState(new TelemetryTestState { Count = 1 });
    await DispatchAction();

    activityListenerHarness.Activities[1].Events.ShouldHaveSingleItem().Name.ShouldBe("state.removed");
    activityListenerHarness.Activities[2].Events.ShouldHaveSingleItem().Name.ShouldBe("state.snapshot");
  }

  public async Task Truncate_Event_Payload_After_Cache_Compare()
  {
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new()
    {
      IncludeSnapshots = true,
      MaxSnapshotChars = 40,
      JsonSerializerOptions = new JsonSerializerOptions
      {
        TypeInfoResolver = TelemetryTestJsonContext.Default
      }
    };

    Harness harness = CreateHarness(timeWarpStateTelemetryOptions);
    harness.StoreRecordingStore.CurrentState.ShouldBeOfType<TelemetryTestState>().Guid =
      Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    using ActivityListenerHarness activityListenerHarness = new();

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeOfType<TelemetryTestState>().Count = 2;

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    activityListenerHarness.Activities.Count.ShouldBe(2);

    ActivityEvent activityEvent = activityListenerHarness.Activities[0].Events.ShouldHaveSingleItem();
    activityEvent.Name.ShouldBe("state.snapshot");
    EventJson(activityEvent).ShouldContain("…(truncated)");
    EventTag(activityEvent, "snapshot.truncated").ShouldBe(true);

    ActivityEvent diffEventActivityEvent = activityListenerHarness.Activities[1].Events.ShouldHaveSingleItem();
    diffEventActivityEvent.Name.ShouldBe("state.diff");
    EventJson(diffEventActivityEvent).ShouldContain("…(truncated)");
    EventTag(diffEventActivityEvent, "snapshot.truncated").ShouldBe(true);
  }

  public async Task Skip_Snapshot_When_IncludeSnapshots_Is_False()
  {
    Harness harness = CreateHarness(includeSnapshots: false);
    using ActivityListenerHarness activityListenerHarness = new();

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    TagValue(recordedActivity, "timewarp.state.snapshot_reason").ShouldBe("option_off");
    recordedActivity.Events.ShouldBeEmpty();
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Skip_Snapshot_When_Json_Property_Names_Collide()
  {
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new()
    {
      IncludeSnapshots = true,
      JsonSerializerOptions = new JsonSerializerOptions
      {
        TypeInfoResolver = TelemetryTestJsonContext.Default.WithAddedModifier
        (
          jsonTypeInfo =>
          {
            foreach (JsonPropertyInfo jsonPropertyInfo in jsonTypeInfo.Properties)
            {
              jsonPropertyInfo.Name = "collision";
            }
          }
        )
      }
    };

    Harness harness = CreateHarness(timeWarpStateTelemetryOptions);
    using ActivityListenerHarness activityListenerHarness = new();

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Ok);
    recordedActivity.Events.ShouldBeEmpty();
    TagValue(recordedActivity, "timewarp.state.snapshot_reason").ShouldBe("serialization_failed");
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  public async Task Skip_Snapshot_When_TypeInfoResolver_Cannot_Describe_The_State()
  {
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new()
    {
      IncludeSnapshots = true,
      JsonSerializerOptions = new JsonSerializerOptions
      {
        TypeInfoResolver = new EmptyJsonTypeInfoResolver()
      }
    };

    Harness harness = CreateHarness(timeWarpStateTelemetryOptions);
    using ActivityListenerHarness activityListenerHarness = new();

    await harness.IncrementBehaviorTelemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );

    RecordedActivity recordedActivity = activityListenerHarness.Activities.ShouldHaveSingleItem();
    TagValue(recordedActivity, "timewarp.state.snapshot_reason").ShouldBe("no_type_info");
    recordedActivity.Events.ShouldBeEmpty();
    harness.StoreRecordingStore.FindStateCallCount.ShouldBe(0);
  }

  private static async Task Dispatch(RecordingStore recordingStore, IStateRenderKind? stateRenderKind)
  {
    TelemetryBehavior<TelemetryTestState.IncrementAction, Unit> telemetryBehavior = new
    (
      NullLogger<TelemetryBehavior<TelemetryTestState.IncrementAction, Unit>>.Instance,
      recordingStore,
      timeWarpStateTelemetryOptions: null,
      timeWarpStateOptions: null,
      stateSnapshotCache: null,
      stateRenderKind: stateRenderKind
    );
    await telemetryBehavior.Handle
    (
      new TelemetryTestState.IncrementAction(),
      (_, _) => new ValueTask<Unit>(Unit.Value),
      CancellationToken.None
    );
  }

  private static Harness CreateHarness(bool includeSnapshots = false)
  {
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new()
    {
      IncludeSnapshots = includeSnapshots,
      JsonSerializerOptions = new JsonSerializerOptions
      {
        TypeInfoResolver = TelemetryTestJsonContext.Default
      }
    };

    return CreateHarness(timeWarpStateTelemetryOptions);
  }

  private static Harness CreateHarness(TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions)
  {
    TelemetryTestState telemetryTestState = new() { Count = 1 };
    RecordingStore recordingStore = new(telemetryTestState);
    StateSnapshotCache stateSnapshotCache = new();

    return new Harness
    {
      StoreRecordingStore = recordingStore,
      IncrementBehaviorTelemetryBehavior = new TelemetryBehavior<TelemetryTestState.IncrementAction, Unit>
      (
        NullLogger<TelemetryBehavior<TelemetryTestState.IncrementAction, Unit>>.Instance,
        recordingStore,
        timeWarpStateTelemetryOptions,
        timeWarpStateOptions: null,
        stateSnapshotCache
      ),
      ThrowBehaviorTelemetryBehavior = new TelemetryBehavior<TelemetryTestState.ThrowAction, Unit>
      (
        NullLogger<TelemetryBehavior<TelemetryTestState.ThrowAction, Unit>>.Instance,
        recordingStore,
        timeWarpStateTelemetryOptions,
        timeWarpStateOptions: null,
        stateSnapshotCache
      )
    };
  }

  private static object? TagValue(RecordedActivity recordedActivity, string key) =>
    recordedActivity.Tags.Single(keyValuePair => keyValuePair.Key == key).Value;

  private static string EventJson(ActivityEvent activityEvent) =>
    activityEvent.Tags.Single(keyValuePair => keyValuePair.Key == "snapshot.json").Value.ShouldBeOfType<string>();

  private static object? EventTag(ActivityEvent activityEvent, string key) =>
    activityEvent.Tags.Single(keyValuePair => keyValuePair.Key == key).Value;

  private sealed class Harness
  {
    public required RecordingStore StoreRecordingStore { get; init; }
    public required TelemetryBehavior<TelemetryTestState.IncrementAction, Unit> IncrementBehaviorTelemetryBehavior { get; init; }
    public required TelemetryBehavior<TelemetryTestState.ThrowAction, Unit> ThrowBehaviorTelemetryBehavior { get; init; }
  }

  private sealed class FixedRenderKind(string name) : IStateRenderKind
  {
    public string? Name { get; } = name;

    public void Observe(bool isInteractive) { }
  }

  private sealed class EmptyJsonTypeInfoResolver : IJsonTypeInfoResolver
  {
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) => null;
  }
}
