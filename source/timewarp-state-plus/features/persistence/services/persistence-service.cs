#region Purpose
// Loads [PersistentState] snapshots from Blazored session/local storage using TimeWarp JSON options.
#endregion

#region Design
// Browser interop is unavailable during prerender. Never overwrite an entry we could not read.
// Reads use the same key and JSON options as PersistentStatePostProcessor.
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
    JsonSerializerOptions = timeWarpStateOptions.JsonSerializerOptions;
  }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "stateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "stateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "stateType is a [PersistentState] state rooted by the generated StateCloneRegistry registration.")]
  public async Task<PersistenceLoadResult> LoadState(Type stateType, PersistentStateMethod persistentStateMethod)
  {
    string storageKey = PersistentStateStorageKey.ForState(stateType);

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
      serializedState = await ReadSerializedState(storageKey, persistentStateMethod);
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
