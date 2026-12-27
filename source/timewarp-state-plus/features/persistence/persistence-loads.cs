#region Purpose
// Share load outcomes between the load handler and every action type in the same store scope.
#endregion

#region Design
// Replace the slot on each load. A late completion from a removed lifetime can only update its own slot.
// Keep only the backup text, never a reference to a superseded state.
#endregion

namespace TimeWarp.Features.Persistence;

public sealed class PersistenceLoads
{
  private readonly ConcurrentDictionary<Type, Entry> Entries = new();

  internal Entry Begin(Type stateType) => Entries[stateType] = new Entry();

  internal Entry? Find(Type stateType) => Entries.GetValueOrDefault(stateType);

  internal sealed class Entry
  {
    public volatile PersistenceLoadOutcome PersistenceLoadOutcome = PersistenceLoadOutcome.StorageNotAvailable;
    public string? RawText;
  }
}
