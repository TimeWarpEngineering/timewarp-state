#region Purpose
// Shared snapshot serialize, cache, and span-event write for action spans and initialization spans.
#endregion

#region Design
// One JSON path so action diffs and initialization snapshots share the cache key (Type.FullName),
// the truncation rule, and the JsonTypeInfo lookup. Callers decide whether a missing type info
// skips the activity. Only caller-supplied options can seed the cached read-only copy.
// Its modifier omits State<T>.Guid from telemetry. A weak key ties the copy to its source.
// State<T> declares only one Guid. Matching its owner preserves user IDs under any naming policy.
// Tag and event names come from InspectorCapture, the wire contract the DevTools viewer reads. This assembly compiles
// that file as an internal type, so the production package takes no reference on the dev-only Export package.

// Serializes stateType and, when the JSON changed, adds a snapshot or diff event.
// Returns false when no event was added. Does not throw.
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

  internal static bool TryRecord
  (
    Activity activity,
    IStore store,
    Type stateType,
    string logName,
    TimeWarpStateTelemetryOptions? timeWarpStateTelemetryOptions,
    TimeWarpStateOptions? timeWarpStateOptions,
    StateSnapshotCache? stateSnapshotCache,
    ILogger logger
  )
  {
    if (!activity.IsAllDataRequested)
    {
      return false;
    }

    if (timeWarpStateTelemetryOptions is null || !timeWarpStateTelemetryOptions.IncludeSnapshots || stateSnapshotCache is null)
    {
      return false;
    }

    try
    {
      JsonTypeInfo? jsonTypeInfo = ResolveTypeInfo(stateType, logName, timeWarpStateTelemetryOptions, timeWarpStateOptions, logger);
      if (jsonTypeInfo is null || !TryCaptureJson(store, stateType, logName, jsonTypeInfo, logger, out string? json))
      {
        return false;
      }

      string cacheKey = stateType.FullName ?? stateType.Name;
      if (json is null)
      {
        RecordRemoval(activity, stateSnapshotCache, cacheKey);
        return true;
      }

      SnapshotChange snapshotChange = stateSnapshotCache.Record(cacheKey, json);
      if (snapshotChange == SnapshotChange.Unchanged)
      {
        return false;
      }

      string eventName = snapshotChange == SnapshotChange.Initial ? InspectorCapture.SnapshotEventName : InspectorCapture.DiffEventName;
      AddEvent(activity, eventName, json, timeWarpStateTelemetryOptions.MaxSnapshotChars);
      return true;
    }
    catch (Exception exception)
    {
      logger.LogDebug
      (
        EventIds.TelemetryBehavior_SnapshotFailedEventId,
        exception,
        "Snapshot recording failed for {ActionType}",
        logName
      );
      return false;
    }
  }

  internal static JsonTypeInfo? ResolveTypeInfo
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

  internal static bool TryCaptureJson
  (
    IStore store,
    Type stateType,
    string logName,
    JsonTypeInfo jsonTypeInfo,
    ILogger logger,
    out string? json
  )
  {
    json = null;
    try
    {
      IState? state = store.FindState(stateType);
      if (state is null) return true;
      json = JsonSerializer.Serialize(state, jsonTypeInfo);
      return true;
    }
    catch (Exception exception)
    {
      logger.LogDebug
      (
        EventIds.TelemetryBehavior_SnapshotFailedEventId,
        exception,
        "Snapshot serialization failed for {ActionType}",
        logName
      );
      return false;
    }
  }

  internal static void RecordRemoval(Activity activity, StateSnapshotCache stateSnapshotCache, string cacheKey)
  {
    stateSnapshotCache.Remove(cacheKey);
    activity.AddEvent(new ActivityEvent(InspectorCapture.RemovedEventName));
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

  internal static void AddEvent(Activity activity, string eventName, string json, int maxSnapshotChars)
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
