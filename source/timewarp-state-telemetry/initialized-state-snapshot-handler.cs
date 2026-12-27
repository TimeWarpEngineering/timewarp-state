#region Purpose
// Records a snapshot after initialization or a successful storage load.
#endregion

#region Design
// Loads can finish before or after the initialization handler and can recur on explicit reload.
// Both events refresh the same cache used by TelemetryBehavior for subsequent action diffs.
#endregion

namespace TimeWarp.State.Telemetry;

public sealed class InitializedStateSnapshotHandler :
  INotificationHandler<StateInitializedNotification>,
  INotificationHandler<StateLoadedNotification>
{
  private readonly ILogger Logger;
  private readonly IStore Store;
  private readonly TimeWarpStateTelemetryOptions? TimeWarpStateTelemetryOptions;
  private readonly TimeWarpStateOptions? TimeWarpStateOptions;
  private readonly StateSnapshotCache? StateSnapshotCache;
  private readonly IStateRenderKind? StateRenderKind;

  public InitializedStateSnapshotHandler
  (
    ILogger<InitializedStateSnapshotHandler> logger,
    IStore store,
    TimeWarpStateTelemetryOptions? timeWarpStateTelemetryOptions = null,
    TimeWarpStateOptions? timeWarpStateOptions = null,
    StateSnapshotCache? stateSnapshotCache = null,
    IStateRenderKind? stateRenderKind = null
  )
  {
    Logger = logger;
    Store = store;
    TimeWarpStateTelemetryOptions = timeWarpStateTelemetryOptions;
    TimeWarpStateOptions = timeWarpStateOptions;
    StateSnapshotCache = stateSnapshotCache;
    StateRenderKind = stateRenderKind;
  }

  public ValueTask Handle(StateInitializedNotification notification, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(notification);
    return Capture(notification.StateType, "Initialized", InspectorCapture.InitKind);
  }

  public ValueTask Handle(StateLoadedNotification notification, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(notification);
    return Capture(notification.StateType, "Loaded", InspectorCapture.LoadKind);
  }

  private ValueTask Capture(Type stateType, string operation, string kind)
  {
    try
    {
      Record(stateType, operation, kind);
    }
    catch (Exception exception)
    {
      Logger.LogDebug
      (
        EventIds.TelemetryBehavior_SnapshotFailedEventId,
        exception,
        "Snapshot failed for {StateType}",
        stateType.Name
      );
    }

    return ValueTask.CompletedTask;
  }

  private void Record(Type stateType, string operation, string kind)
  {
    if (!TimeWarpStateTelemetry.ActivitySource.HasListeners())
    {
      return;
    }

    if (TimeWarpStateTelemetryOptions is null || !TimeWarpStateTelemetryOptions.IncludeSnapshots)
    {
      return;
    }

    if (StateSnapshotCache is null)
    {
      return;
    }

    string stateTypeName = stateType.Name;
    string logName = stateTypeName + "." + operation;
    JsonTypeInfo? jsonTypeInfo = StateSnapshotRecorder.ResolveTypeInfo
    (
      stateType,
      logName,
      TimeWarpStateTelemetryOptions,
      TimeWarpStateOptions,
      Logger
    );
    if (jsonTypeInfo is null)
    {
      return;
    }

    using Activity? activity = TimeWarpStateTelemetry.ActivitySource.StartActivity
    (
      logName,
      ActivityKind.Internal
    );
    if (activity is null || !activity.IsAllDataRequested)
    {
      return;
    }

    activity.SetTag(InspectorCapture.ActionTagName, kind);
    activity.SetTag(InspectorCapture.StateTypeTagName, stateTypeName);
    activity.SetTag(InspectorCapture.KindTagName, kind);
    StateSnapshotRecorder.TagOrigin(activity, Store, StateRenderKind);

    if (!StateSnapshotRecorder.TryCaptureJson(Store, stateType, logName, jsonTypeInfo, Logger, out string? json))
    {
      activity.SetStatus(ActivityStatusCode.Error, "snapshot failed");
      return;
    }

    string cacheKey = stateType.FullName ?? stateType.Name;
    if (json is null)
    {
      StateSnapshotRecorder.RecordRemoval(activity, StateSnapshotCache, cacheKey);
      activity.SetStatus(ActivityStatusCode.Ok);
      return;
    }

    StateSnapshotCache.Record(cacheKey, json);
    StateSnapshotRecorder.AddEvent
    (
      activity,
      InspectorCapture.SnapshotEventName,
      json,
      TimeWarpStateTelemetryOptions.MaxSnapshotChars
    );
    activity.SetStatus(ActivityStatusCode.Ok);
  }
}
