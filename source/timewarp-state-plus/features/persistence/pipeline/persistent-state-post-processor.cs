#region Purpose
// After each nested IAction, saves [PersistentState] snapshots to Blazored session or local storage.
#endregion

#region Design
// Enclosing state type and [PersistentState] are cached per closed generic so the hot path does not reflect on every IAction.
// Serialize only after Session/Local storage is present. PreRender and Server are not enum values.
// Serialize with TimeWarpStateOptions.JsonSerializerOptions and write the JSON string (SetItemAsStringAsync) under FullName.
// Require a load outcome before saving. A failed backup leaves the primary key intact for retry.
// Storage services stay optional: skip + warning when Blazored is not registered.

// Disambiguate from Microsoft.AspNetCore.Components.PersistentStateAttribute (added in .NET 10),
// which collides with TimeWarp's attribute under the global Components using.
// Pipeline behavior that saves a [PersistentState] state to its configured store after each of its actions.
// Opt-in: the host declares [assembly: MediatorBehavior(typeof(PersistentStatePostProcessor<,>), order: ..., Scope = typeof(ClientPipeline))]
// and registers the Blazored storage services it uses. The behavior is woven at compile time for every
// host of that assembly (including test hosts), so the storage services are optional dependencies: when
// a [PersistentState] state is handled and its storage service is not registered, the save is
// skipped with a warning instead of failing the action.
// New writes use the state's FullName as the storage key. Load (see PersistenceService)
// tries FullName first, then the simple Name. JSON uses
// TimeWarpStateOptions.JsonSerializerOptions.
#endregion

namespace TimeWarp.State.Plus;

using PersistentStateAttribute = TimeWarp.Features.Persistence.PersistentStateAttribute;

public sealed class PersistentStatePostProcessor<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull, IAction
{
  private static readonly Type? EnclosingStateType;
  private static readonly PersistentStateAttribute? CachedPersistentStateAttribute;

  private readonly ILogger Logger;
  private readonly IStore Store;
  private readonly PersistenceLoads? PersistenceLoads;
  private readonly TimeWarpStateOptions TimeWarpStateOptions;
  private readonly ISessionStorageService? SessionStorageService;
  private readonly ILocalStorageService? LocalStorageService;

  static PersistentStatePostProcessor()
  {
    if (!typeof(TRequest).TryGetEnclosingStateType(out Type? enclosingStateType) || enclosingStateType is null)
    {
      return;
    }

    EnclosingStateType = enclosingStateType;
    CachedPersistentStateAttribute = ReadPersistentStateAttribute(enclosingStateType);
  }

  public PersistentStatePostProcessor
  (
    IStore store,
    ILogger<PersistentStatePostProcessor<TRequest, TResponse>> logger,
    TimeWarpStateOptions timeWarpStateOptions,
    ISessionStorageService? sessionStorageService = null,
    ILocalStorageService? localStorageService = null,
    PersistenceLoads? persistenceLoads = null
  )
  {
    ArgumentNullException.ThrowIfNull(timeWarpStateOptions);
    Store = store;
    PersistenceLoads = persistenceLoads;
    SessionStorageService = sessionStorageService;
    LocalStorageService = localStorageService;
    TimeWarpStateOptions = timeWarpStateOptions;
    Logger = logger;
  }

  public async ValueTask<TResponse> Handle
  (
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken
  )
  {
    PersistenceLoads.Entry? entry = EnclosingStateType is null ? null : PersistenceLoads?.Find(EnclosingStateType);
    TResponse response = await next(request, cancellationToken);

    if (entry is null || entry.LifetimeCancellationToken.IsCancellationRequested || entry.PersistenceLoadOutcome == PersistenceLoadOutcome.StorageNotAvailable) return response;

    try
    {
      await SaveAsync(entry);
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "Could not persist {StateType}", EnclosingStateType);
    }

    return response;
  }

  private async Task SaveAsync(PersistenceLoads.Entry entry)
  {
    if (EnclosingStateType is null || CachedPersistentStateAttribute is null) return;
    IState? state = Store.FindState(EnclosingStateType);
    if (state is null) return;
    string storageKey = PersistentStateStorageKey.ForWrite(EnclosingStateType);

    switch (CachedPersistentStateAttribute.PersistentStateMethod)
    {
      case PersistentStateMethod.SessionStorage:
        if (SessionStorageService is null)
        {
          LogMissingStorage<ISessionStorageService>(EnclosingStateType);
          break;
        }

        await WriteAsync
        (
          SessionStorageService.SetItemAsStringAsync,
          EventIds.PersistentStatePostProcessor_SaveToSessionStorageEventId,
          "Session Storage",
          entry,
          storageKey,
          state,
          CancellationToken.None
        );
        break;
      case PersistentStateMethod.LocalStorage:
        if (LocalStorageService is null)
        {
          LogMissingStorage<ILocalStorageService>(EnclosingStateType);
          break;
        }

        await WriteAsync
        (
          LocalStorageService.SetItemAsStringAsync,
          EventIds.PersistentStatePostProcessor_SaveToLocalStorageEventId,
          "Local Storage",
          entry,
          storageKey,
          state,
          CancellationToken.None
        );
        break;
      default:
        throw new InvalidOperationException($"The {CachedPersistentStateAttribute.PersistentStateMethod} is not supported.");
    }
  }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "PersistentStateAttribute is on state types the clone generator roots. The attribute type is referenced by this assembly.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "PersistentStateAttribute is on state types the clone generator roots. The attribute type is referenced by this assembly.")]
  private static PersistentStateAttribute? ReadPersistentStateAttribute(Type stateType) =>
    stateType.GetCustomAttribute<PersistentStateAttribute>();

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "EnclosingStateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "EnclosingStateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  private string SerializeState(object state) =>
    JsonSerializer.Serialize(state, EnclosingStateType!, TimeWarpStateOptions.JsonSerializerOptions);

  private async Task WriteAsync
  (
    Func<string, string, CancellationToken, ValueTask> setItemAsStringAsync,
    EventId eventId,
    string storageKind,
    PersistenceLoads.Entry entry,
    string storageKey,
    object state,
    CancellationToken cancellationToken
  )
  {
    string serializedState = SerializeState(state);
    if (Logger.IsEnabled(LogLevel.Trace))
    {
      Logger.LogTrace
      (
        eventId,
        "Save {StateTypeName} to {StorageKind} with value {json}",
        EnclosingStateType!.FullName,
        storageKind,
        serializedState
      );
    }

    if (entry.PersistenceLoadOutcome == PersistenceLoadOutcome.Unreadable && entry.RawText is string rawText)
    {
      await setItemAsStringAsync(storageKey + ".unreadable", rawText, cancellationToken);
      entry.RawText = null;
    }

    await setItemAsStringAsync(storageKey, serializedState, cancellationToken);
  }

  private void LogMissingStorage<TService>(Type stateType) =>
    Logger.LogWarning
    (
      EventIds.PersistentStatePostProcessor_StorageNotRegisteredEventId,
      "{StateTypeName} is [PersistentState] but no {ServiceName} is registered; skipping persistence. Register it (e.g. AddBlazoredSessionStorage/AddBlazoredLocalStorage) in the host.",
      stateType.FullName,
      typeof(TService).Name
    );
}
