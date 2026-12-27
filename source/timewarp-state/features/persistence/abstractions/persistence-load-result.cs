#region Purpose
// Distinguish an empty slot from a load that would make overwriting browser storage unsafe.
#endregion

#region Design
// Only Loaded carries a state. Unreadable carries the exact text to back up before saving.
#endregion

namespace TimeWarp.Features.Persistence;

public enum PersistenceLoadOutcome
{
  StorageNotAvailable,
  NothingStored,
  Unreadable,
  Loaded
}

public sealed record PersistenceLoadResult(PersistenceLoadOutcome PersistenceLoadOutcome, IState? State = null, string? RawText = null);
