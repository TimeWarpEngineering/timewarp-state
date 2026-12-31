#region Purpose
// Request and handler that (re)load a [PersistentState] state from its configured storage and put it in the Store.
#endregion

#region Design
// TryRollback compares snapshot identity so a pending read cannot overwrite a newer action.
// Hand-written rather than generated: the TimeWarp.Mediator generator cannot see other generators' output, so a
// generated handler was never linked (NoHandlerException). States without [PersistentState] are skipped.
// The generated mediator registers this handler in every Plus host, including hosts without persistence.
// Optional IPersistenceService lets the factory construct the handler there. A load then warns and leaves the store unchanged.

// Disambiguate from Microsoft.AspNetCore.Components.PersistentStateAttribute (added in .NET 10).
// A Mediator request to (re)load a [PersistentState] state from its configured store.
// This is hand-written (not source-generated) on purpose. TimeWarp.Mediator links handlers at
// compile time via its own source generator, which only sees the original syntax trees — never
// the output of another generator. The previous design generated a per-state
// LoadActionSet.Handler in the persistence generator, so the mediator never saw or linked
// it and dispatching the load action threw NoHandlerException at runtime.
// A single hand-written request + handler lives in source, so the mediator generator links it.
#endregion

namespace TimeWarp.State.Plus.PersistentState;

using PersistentStateAttribute = TimeWarp.Features.Persistence.PersistentStateAttribute;

public class LoadPersistentStateRequest : IRequest
{
  public LoadPersistentStateRequest(Type stateType) => StateType = stateType;

  public Type StateType { get; }
}

public class LoadPersistentStateRequestHandler : IRequestHandler<LoadPersistentStateRequest>
{
  private readonly IStore Store;
  private readonly IPublisher<ClientPipeline> Publisher;
  private readonly PersistenceLoads? PersistenceLoads;
  private readonly IPersistenceService? PersistenceService;
  private readonly ILogger<LoadPersistentStateRequestHandler> Logger;

  public LoadPersistentStateRequestHandler
  (
    IStore store,
    IPublisher<ClientPipeline> publisher,
    ILogger<LoadPersistentStateRequestHandler> logger,
    IPersistenceService? persistenceService = null,
    PersistenceLoads? persistenceLoads = null
  )
  {
    Store = store;
    Publisher = publisher;
    PersistenceLoads = persistenceLoads;
    PersistenceService = persistenceService;
    Logger = logger;
  }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "PersistentStateAttribute is on state types the clone generator roots. The attribute type is referenced by this assembly.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "PersistentStateAttribute is on state types the clone generator roots. The attribute type is referenced by this assembly.")]
  public async ValueTask Handle(LoadPersistentStateRequest request, CancellationToken cancellationToken)
  {
    Type stateType = request.StateType;
    PersistentStateAttribute? persistentStateAttribute = stateType.GetCustomAttribute<PersistentStateAttribute>();

    if (persistentStateAttribute is null)
    {
      Logger.LogDebug("LoadPersistentStateRequest: {StateType} is not [PersistentState]; skipping load", stateType.Name);
      return;
    }

    if (PersistenceService is null)
    {
      Logger.LogWarning
      (
        "Cannot load {StateType}. Call AddTimeWarpStatePersistence() to enable persistence",
        stateType.Name
      );
      return;
    }

    (IState initialState, CancellationToken lifetimeCancellationToken) = Store.GetForDispatch(stateType);
    PersistenceLoadResult persistenceLoadResult = await PersistenceService.LoadState(stateType, persistentStateAttribute.PersistentStateMethod);
    if (lifetimeCancellationToken.IsCancellationRequested) return;

    bool loaded = persistenceLoadResult.PersistenceLoadOutcome == PersistenceLoadOutcome.Loaded;
    if (loaded && (persistenceLoadResult.State is not IState loadedState || !Store.TryRollback(stateType, initialState, loadedState))) return;

    PersistenceLoads?.Publish(stateType, lifetimeCancellationToken, persistenceLoadResult);
    if (loaded)
    {
      await Publisher.Publish(new StateLoadedNotification(stateType), cancellationToken);
    }

    Logger.LogTrace("Load of {StateType} finished with {PersistenceLoadOutcome}", stateType.Name, persistenceLoadResult.PersistenceLoadOutcome);
  }
}
