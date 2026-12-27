#region Purpose
// Emits one Activity per dispatched IAction with metadata; optional JSON snapshots as span events.
#endregion

#region Design
// Hot path: ActivitySource.HasListeners() then StartActivity. No GetState, no JSON, no snapshot
// cache when there is no listener or the span is unsampled.
// Default tags: nested DeclaringType action name, state type name, store Guid.
// timewarp.state.render is set only when the host registered IStateRenderKind and Observe ran.
// The Activity measures duration. Snapshots require IncludeSnapshots, IsAllDataRequested and
// JsonTypeInfo from StateSnapshotRecorder's cached read-only copy of caller options. It omits
// State<T>.Guid. Never call JsonSerializer.Serialize(object) on open TState.
// Action and initialization snapshots share the recorder's cache key. Diffs compare full JSON.
// MaxSnapshotChars truncates only the event payload.
// Type names from typeof and DeclaringType; no AssemblyQualifiedName or Type.GetType.
// Per-closed-generic Type/Name are static readonly (finding 19). Snapshot failures never fail the action.

// Pipeline behavior that records one OpenTelemetry Activity per TimeWarp.State action.
// Woven at compile time by [assembly: MediatorBehavior] into ClientPipeline.
// Order 350 sits inside StateTransactionBehavior so handler failures are Error before
// the transaction swallows them. Failures include the exception message and exception event even
// with snapshots off. Only an OperationCanceledException carrying the cancelled request token
// gets timewarp.state.cancelled=true, Unset status and no exception event. An independent timeout
// stays an error even if the request token was also cancelled. Both paths rethrow.
// GetFromJsonAsync can throw with a linked token while reading the response body. Telemetry
// cannot distinguish that token from an independent timeout token, so it records an error.
// To give request cancellation precedence, a handler can catch OperationCanceledException
// and call cancellationToken.ThrowIfCancellationRequested() before rethrowing.
// State JSON is a span event, and only when the host opts in and supplies JsonTypeInfo.
// The action type.
// The handler response type.
// Creates the behavior. Snapshot services are optional; metadata spans need only IStore for the type weave.
#endregion

namespace TimeWarp.State.Telemetry;

public sealed class TelemetryBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull, IAction
{
  private static readonly Type ActionType = typeof(TRequest);
  private static readonly string ActionTypeName;
  private static readonly Type? EnclosingStateType;
  private static readonly string ActivityName;

  private const string ActionTagName = InspectorCapture.ActionTagName;

  private readonly ILogger Logger;
  private readonly IStore Store;
  private readonly TimeWarpStateTelemetryOptions? TimeWarpStateTelemetryOptions;
  private readonly TimeWarpStateOptions? TimeWarpStateOptions;
  private readonly StateSnapshotCache? StateSnapshotCache;
  private readonly IStateRenderKind? StateRenderKind;

  static TelemetryBehavior()
  {
    if (typeof(TRequest).TryGetEnclosingStateType(out Type? enclosingStateType) && enclosingStateType is not null)
    {
      EnclosingStateType = enclosingStateType;
    }

    ActivityName = NestedTypeName(ActionType, stopAtType: null);
    ActionTypeName = NestedTypeName(ActionType, stopAtType: EnclosingStateType);
  }

  public TelemetryBehavior
  (
    ILogger<TelemetryBehavior<TRequest, TResponse>> logger,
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

    Logger.LogDebug
    (
      EventIds.TelemetryBehavior_ConstructingEventId,
      "constructing {ClassName}<{RequestType},{ResponseType}>",
      nameof(TelemetryBehavior<TRequest, TResponse>),
      ActivityName,
      typeof(TResponse).Name
    );
  }

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    if (!TimeWarpStateTelemetry.ActivitySource.HasListeners())
    {
      return await next(request, cancellationToken);
    }

    using Activity? activity = TimeWarpStateTelemetry.ActivitySource.StartActivity
    (
      ActivityName,
      ActivityKind.Internal
    );

    if (activity is null)
    {
      return await next(request, cancellationToken);
    }

    activity.SetTag(ActionTagName, ActionTypeName);
    if (EnclosingStateType is not null)
    {
      StateSnapshotRecorder.TagState(activity, EnclosingStateType);
    }

    StateSnapshotRecorder.TagOrigin(activity, Store, StateRenderKind);

    try
    {
      TResponse response = await next(request, cancellationToken);
      activity.SetStatus(ActivityStatusCode.Ok);
      TryRecordSnapshot(activity);
      return response;
    }
    catch (OperationCanceledException operationCanceledException) when
      (cancellationToken.IsCancellationRequested && operationCanceledException.CancellationToken == cancellationToken)
    {
      activity.SetTag(InspectorCapture.CancelledTagName, true);
      throw;
    }
    catch (Exception exception)
    {
      activity.SetStatus(ActivityStatusCode.Error, exception.Message);
      activity.AddException(exception);
      throw;
    }
  }

  private void TryRecordSnapshot(Activity activity)
  {
    StateSnapshotRecorder.TryRecord
    (
      activity,
      Store,
      EnclosingStateType,
      ActionTypeName,
      TimeWarpStateTelemetryOptions,
      TimeWarpStateOptions,
      StateSnapshotCache,
      Logger
    );
  }

  private static string NestedTypeName(Type type, Type? stopAtType)
  {
    List<string> names = [];
    Type? currentType = type;
    while (currentType is not null && currentType != stopAtType)
    {
      names.Add(currentType.Name);
      currentType = currentType.DeclaringType;
    }

    names.Reverse();
    return string.Join(".", names);
  }
}
