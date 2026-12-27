#region Purpose
// Shared snapshot serialize, cache, and span-event write for action spans and initialization spans.
#endregion

#region Design
// Scan other types only after actions. Initialization runs under a per-state lock.
// One JSON path so action diffs and initialization snapshots share the cache key (Type.FullName),
// the truncation rule, and the JsonTypeInfo lookup. Initialization and load always refresh
// the full snapshot. Only caller-supplied options can seed the cached read-only copy.
// Its modifier omits State<T>.Guid from telemetry. A weak key ties the copy to its source.
// State<T> declares only one Guid. Matching its owner preserves user IDs under any naming policy.
// Missing resolver or JsonTypeInfo skips the snapshot and logs at Debug level.
// Tag and event names come from InspectorCapture, the wire contract the DevTools viewer reads. This assembly compiles
// that file as an internal type, so the production package takes no reference on the dev-only Export package.
#endregion

namespace TimeWarp.State.Telemetry;

internal static class StateSnapshotRecorder
{
  private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<JsonSerializerOptions, JsonSerializerOptions> SnapshotOptionsConditionalWeakTable = new();

  private static JsonSerializerOptions CreateSnapshotOptions(JsonSerializerOptions sourceJsonSerializerOptions)
  {
    JsonSerializerOptions snapshotJsonSerializerOptions = new(sourceJsonSerializerOptions)
    {
      TypeInfoResolver = sourceJsonSerializerOptions.TypeInfoResolver!.WithAddedModifier(ExcludeCloneIdentity)
    };
    snapshotJsonSerializerOptions.MakeReadOnly();
    return snapshotJsonSerializerOptions;
  }

  private static void ExcludeCloneIdentity(JsonTypeInfo jsonTypeInfo)
  {
    foreach (JsonPropertyInfo jsonPropertyInfo in jsonTypeInfo.Properties)
    {
      if (jsonPropertyInfo.PropertyType == typeof(Guid) &&
          jsonPropertyInfo.DeclaringType is { IsGenericType: true } declaringType &&
          declaringType.GetGenericTypeDefinition() == typeof(State<>))
      {
        jsonPropertyInfo.ShouldSerialize = static (_, _) => false;
      }
    }
  }

  internal static void TagState(Activity activity, Type stateType)
  {
    activity.SetTag(InspectorCapture.StateTypeTagName, stateType.Name);
    activity.SetTag(InspectorCapture.StateFullNameTagName, stateType.FullName ?? stateType.Name);
  }

  internal static void TryRecord
  (
    Activity activity,
    IStore store,
    Type? stateType,
    string logName,
    TimeWarpStateTelemetryOptions? timeWarpStateTelemetryOptions,
    TimeWarpStateOptions? timeWarpStateOptions,
    StateSnapshotCache? stateSnapshotCache,
    ILogger logger,
    bool fullSnapshot = false
  )
  {
    if (!activity.IsAllDataRequested) return;

    if (timeWarpStateTelemetryOptions is null || !timeWarpStateTelemetryOptions.IncludeSnapshots || stateSnapshotCache is null)
    {
      if (stateType is not null) activity.SetTag(InspectorCapture.SnapshotReasonTagName, InspectorCapture.SnapshotOptionOff);
      return;
    }

    try
    {
      if (!fullSnapshot)
      {
        foreach (string removedName in stateSnapshotCache.RemoveMissing(store, stateType))
        {
          AddRemoval(activity, removedName);
        }
      }

      if (stateType is null) return;

      JsonTypeInfo? jsonTypeInfo = ResolveTypeInfo(stateType, logName, timeWarpStateTelemetryOptions, timeWarpStateOptions, logger);
      if (jsonTypeInfo is null)
      {
        activity.SetTag(InspectorCapture.SnapshotReasonTagName, InspectorCapture.SnapshotNoTypeInfo);
        return;
      }

      string cacheKey = stateType.FullName ?? stateType.Name;
      IState? state = store.FindState(stateType);
      if (state is null)
      {
        stateSnapshotCache.Remove(cacheKey);
        AddRemoval(activity, cacheKey);
        return;
      }

      string json = JsonSerializer.Serialize(state, jsonTypeInfo);
      SnapshotChange snapshotChange = stateSnapshotCache.Record(cacheKey, json, stateType);
      if (!fullSnapshot && snapshotChange == SnapshotChange.Unchanged)
      {
        activity.SetTag(InspectorCapture.SnapshotReasonTagName, InspectorCapture.SnapshotUnchanged);
        return;
      }

      string eventName = fullSnapshot || snapshotChange == SnapshotChange.Initial
        ? InspectorCapture.SnapshotEventName
        : InspectorCapture.DiffEventName;
      AddEvent(activity, eventName, json, timeWarpStateTelemetryOptions.MaxSnapshotChars);
    }
    catch (Exception exception)
    {
      activity.SetTag(InspectorCapture.SnapshotReasonTagName, InspectorCapture.SnapshotSerializationFailed);
      if (fullSnapshot) activity.SetStatus(ActivityStatusCode.Error, "snapshot failed");
      logger.LogDebug
      (
        EventIds.TelemetryBehavior_SnapshotFailedEventId,
        exception,
        "Snapshot recording failed for {ActionType}",
        logName
      );
    }
  }

  private static JsonTypeInfo? ResolveTypeInfo
  (
    Type stateType,
    string logName,
    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions,
    TimeWarpStateOptions? timeWarpStateOptions,
    ILogger logger
  )
  {
    JsonSerializerOptions? jsonSerializerOptions = timeWarpStateTelemetryOptions.JsonSerializerOptions ?? timeWarpStateOptions?.JsonSerializerOptions;
    if (jsonSerializerOptions?.TypeInfoResolver is null)
    {
      logger.LogDebug
      (
        EventIds.TelemetryBehavior_SnapshotSkippedEventId,
        "Skipping snapshot for {ActionType}: no JSON type info resolver",
        logName
      );
      return null;
    }

    JsonSerializerOptions snapshotJsonSerializerOptions = SnapshotOptionsConditionalWeakTable.GetValue(jsonSerializerOptions, CreateSnapshotOptions);
    if (!snapshotJsonSerializerOptions.TryGetTypeInfo(stateType, out JsonTypeInfo? jsonTypeInfo))
    {
      logger.LogDebug
      (
        EventIds.TelemetryBehavior_SnapshotSkippedEventId,
        "Skipping snapshot for {ActionType}: no JsonTypeInfo for {StateType}",
        logName,
        stateType.Name
      );
    }

    return jsonTypeInfo;
  }

  internal static void TagOrigin(Activity activity, IStore store, IStateRenderKind? stateRenderKind)
  {
    activity.SetTag(InspectorCapture.StoreTagName, store.Guid.ToString("D"));
    string? render = stateRenderKind?.Name;
    if (!string.IsNullOrEmpty(render))
    {
      activity.SetTag(InspectorCapture.RenderTagName, render);
    }
  }

  private static void AddRemoval(Activity activity, string stateName) =>
    activity.AddEvent
    (
      new ActivityEvent
      (
        InspectorCapture.RemovedEventName,
        tags: new ActivityTagsCollection { { InspectorCapture.StateFullNameTagName, stateName } }
      )
    );

  private static void AddEvent(Activity activity, string eventName, string json, int maxSnapshotChars)
  {
    bool snapshotTruncated = maxSnapshotChars > 0 && json.Length > maxSnapshotChars;
    activity.AddEvent
    (
      new ActivityEvent
      (
        eventName,
        tags: new ActivityTagsCollection
        {
          { InspectorCapture.SnapshotJsonTagName, Truncate(json, maxSnapshotChars) },
          { InspectorCapture.SnapshotTruncatedTagName, snapshotTruncated }
        }
      )
    );
  }

  private static string Truncate(string json, int maxSnapshotChars)
  {
    if (maxSnapshotChars <= 0 || json.Length <= maxSnapshotChars)
    {
      return json;
    }

    return string.Concat(json.AsSpan(0, maxSnapshotChars), "…(truncated)");
  }
}
