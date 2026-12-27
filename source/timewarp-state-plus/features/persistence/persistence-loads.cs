#region Purpose
// Share load outcomes between the load handler and every action type in the same store scope.
#endregion

#region Design
// Keep the last usable outcome during a reload. A removed lifetime cannot replace a newer entry.
// Keep only the backup text, never a reference to a superseded state.
#endregion

namespace TimeWarp.Features.Persistence;

public sealed class PersistenceLoads
{
  private readonly ConcurrentDictionary<Type, Entry> Entries = new();

  internal void Publish(Type stateType, CancellationToken lifetimeCancellationToken, PersistenceLoadResult persistenceLoadResult)
  {
    Entry entry = new(lifetimeCancellationToken, persistenceLoadResult);
    Entries.AddOrUpdate(stateType, entry, (_, previousEntry) =>
      lifetimeCancellationToken.IsCancellationRequested ||
      (previousEntry.LifetimeCancellationToken == lifetimeCancellationToken && persistenceLoadResult.PersistenceLoadOutcome == PersistenceLoadOutcome.StorageNotAvailable)
        ? previousEntry
        : entry);
  }

  internal Entry? Find(Type stateType) => Entries.GetValueOrDefault(stateType);

  internal sealed class Entry(CancellationToken lifetimeCancellationToken, PersistenceLoadResult persistenceLoadResult)
  {
    public CancellationToken LifetimeCancellationToken { get; } = lifetimeCancellationToken;
    public PersistenceLoadOutcome PersistenceLoadOutcome { get; } = persistenceLoadResult.PersistenceLoadOutcome;
    public string? RawText = persistenceLoadResult.RawText;
  }
}
