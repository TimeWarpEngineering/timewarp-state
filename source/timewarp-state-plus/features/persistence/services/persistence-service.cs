#region Purpose
// Loads [PersistentState] snapshots from Blazored session/local storage using TimeWarp JSON options.
#endregion

#region Design
// Browser interop is unavailable during prerender. Never overwrite an entry we could not read.
// Deserialize with a clone of TimeWarpStateOptions.JsonSerializerOptions (PropertyNameCaseInsensitive)
// so leftover Blazored PascalCase payloads under the simple Name key still bind; do not mutate the shared Store options.
// Key lookup is FullName then Name: new writes use FullName; leftover simple-name entries still load.
// Session and local storage services are optional. A missing service logs and loads nothing, matching
// PersistentStatePostProcessor. Register both with AddTimeWarpStatePersistence plus the Blazored helpers.

// Loads persisted state from browser storage.
// New writes (see PersistentStatePostProcessor) store under the state's FullName.
// Load tries that key first, then the simple Name so existing session/local entries are not dropped.
// JSON uses a case-insensitive clone of TimeWarpStateOptions.JsonSerializerOptions
// so leftover Blazored PascalCase payloads under the simple Name key still bind.
#endregion

namespace TimeWarp.Features.Persistence;

public class PersistenceService : IPersistenceService
{
  private readonly JsonSerializerOptions JsonSerializerOptions;
  private readonly ISessionStorageService? SessionStorageService;
  private readonly ILocalStorageService? LocalStorageService;
  private readonly ILogger<PersistenceService> Logger;
  private readonly ISender<ClientPipeline> Sender;

  public PersistenceService
  (
    ISender<ClientPipeline> sender,
    ILogger<PersistenceService> logger,
    TimeWarpStateOptions timeWarpStateOptions,
    ISessionStorageService? sessionStorageService = null,
    ILocalStorageService? localStorageService = null
  )
  {
    ArgumentNullException.ThrowIfNull(timeWarpStateOptions);
    Sender = sender;
    SessionStorageService = sessionStorageService;
    LocalStorageService = localStorageService;
    Logger = logger;
    JsonSerializerOptions = new JsonSerializerOptions(timeWarpStateOptions.JsonSerializerOptions)
    {
      PropertyNameCaseInsensitive = true
    };
  }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "stateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "stateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "stateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  public async Task<PersistenceLoadResult> LoadState(Type stateType, PersistentStateMethod persistentStateMethod)
  {
    string writeKey = PersistentStateStorageKey.ForWrite(stateType);

    Logger.LogInformation(EventIds.PersistenceService_LoadStateEventId, message: "Loading State for {stateType}", stateType);

    if ((persistentStateMethod == PersistentStateMethod.SessionStorage && SessionStorageService is null) ||
        (persistentStateMethod == PersistentStateMethod.LocalStorage && LocalStorageService is null))
    {
      Logger.LogWarning(EventIds.PersistenceService_StorageNotRegisteredEventId, "Storage is not registered for {StateType}", stateType);
      return new(PersistenceLoadOutcome.StorageNotAvailable);
    }

    string? serializedState;
    try
    {
      serializedState = await ReadSerializedState(writeKey, persistentStateMethod);
      if (serializedState is null && stateType.Name != writeKey)
      {
        serializedState = await ReadSerializedState(stateType.Name, persistentStateMethod);
      }
    }
    catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message.Contains("statically rendered", StringComparison.OrdinalIgnoreCase) ||
                                                      invalidOperationException.Message.Contains("prerender", StringComparison.OrdinalIgnoreCase))
    {
      Logger.LogDebug(invalidOperationException, "Storage unavailable for {StateType}", stateType);
      return new(PersistenceLoadOutcome.StorageNotAvailable);
    }
    catch (Exception exception)
    {
      Logger.LogWarning(exception, "Could not read storage for {StateType}. Without a prior successful load, changes will not be saved.", stateType);
      return new(PersistenceLoadOutcome.StorageNotAvailable);
    }

    if (serializedState is null) return new(PersistenceLoadOutcome.NothingStored);

    try
    {
      if (JsonSerializer.Deserialize(serializedState, stateType, JsonSerializerOptions) is not IState state)
      {
        throw new JsonException("The stored value is not a state.");
      }

      state.Sender = Sender;
      return new(PersistenceLoadOutcome.Loaded, state);
    }
    catch (Exception exception)
    {
      Logger.LogError
      (
        EventIds.PersistenceService_LoadState_DeserializationErrorEventId,
        exception,
        "Error deserializing state for {StateType}",
        stateType
      );
      return new(PersistenceLoadOutcome.Unreadable, RawText: serializedState);
    }
  }

  private ValueTask<string?> ReadSerializedState(string storageKey, PersistentStateMethod persistentStateMethod) =>
    persistentStateMethod switch
    {
      PersistentStateMethod.SessionStorage => SessionStorageService!.GetItemAsStringAsync(storageKey),
      PersistentStateMethod.LocalStorage => LocalStorageService!.GetItemAsStringAsync(storageKey),
      _ => throw new ArgumentOutOfRangeException(nameof(persistentStateMethod))
    };
}
