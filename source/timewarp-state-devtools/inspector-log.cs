#region Purpose
// Process-wide action log shared by HTTP ingest and the Blazor circuit.
#endregion

#region Design
// IStore is scoped. An ingest request and a circuit would otherwise each hold an empty log.
// This mailbox is the one list both sides see. Add raises Changed outside the lock; the circuit
// dispatches NoteDataChanged, which re-renders from Snapshot. SetPaused and Clear raise Changed too,
// so a second tab sees the shared pause flag and list. Pause parks spans in Pending so they
// stay out of the displayed list until SetPaused(false) moves them onto Entries inside the same lock,
// so no ingest can interleave and Entries stays in sequence order. UI actions never call Add.
// LatestByStoreAndState tracks the newest snapshot per store and state type since the last Clear.
// ListStores orders stores by their first span, newest first. Current state is StoreSelection.Default:
// the newest store that is not a prerender, so a prerender from enhanced navigation does not replace
// the live circuit's fold. A later span on an older store updates that store's fold only.
// FoldThrough walks that store's entries up to the asked sequence. Trim does not touch the index:
// an idle state whose only snapshot was evicted from the display cap still appears in its store's fold.
// Only Clear resets the index. WithSequence copies every ActionLogEntry field, including Runtime,
// because the stored row is a new instance.

// True when new spans wait in the pause buffer.
// Latest snapshot per state type for the default store (StoreSelection.Default):
// the newest store that is not a prerender. One slot per state in that store.
// Latest snapshot per state type for the store that owns sequence,
// among that store's visible entries with ActionLogEntry.Sequence less than or equal to it.
// Appends entry to the visible list, or to the pause buffer when paused.
// Assigns ActionLogEntry.Sequence.
// Sets the pause flag and raises Changed when the flag changed, so every circuit
// refreshes its pause display. Resuming moves the pause buffer onto the visible list in the same
// lock acquisition, so no concurrent Add can interleave with the flush.
// Drops visible spans and the pause buffer.
// When true and anything was dropped, raises Changed so every circuit refreshes.
#endregion

namespace TimeWarp.State.DevTools;

public sealed class InspectorLog
{
  public const int MaxEntries = 500;

  private readonly object Sync = new();
  private readonly List<ActionLogEntry> Entries = [];
  private readonly List<ActionLogEntry> Pending = [];
  private readonly Dictionary<string, FoldedState> LatestByStoreAndState = new(StringComparer.Ordinal);
  private long NextSequence = 1;
  private bool Paused;

  public event Action? Changed;

  public bool IsPaused
  {
    get
    {
      lock (Sync)
      {
        return Paused;
      }
    }
  }

  public IReadOnlyList<ActionLogEntry> Snapshot()
  {
    lock (Sync)
    {
      return Entries.ToArray();
    }
  }

  public IReadOnlyList<StoreSummary> ListStores()
  {
    lock (Sync)
    {
      return OrderStores(CollectStores());
    }
  }

  public IReadOnlyList<FoldedState> FoldCurrent()
  {
    lock (Sync)
    {
      StoreSummary? storeSummary = StoreSelection.Default(OrderStores(CollectStores()));
      return storeSummary is null ? [] : FoldStoreLocked(storeSummary.StoreId);
    }
  }

  public IReadOnlyList<FoldedState> FoldStore(string storeId)
  {
    ArgumentNullException.ThrowIfNull(storeId);
    lock (Sync)
    {
      return FoldStoreLocked(storeId);
    }
  }

  public IReadOnlyList<FoldedState> FoldThrough(long sequence)
  {
    lock (Sync)
    {
      string? storeId = StoreIdOf(sequence);
      Dictionary<string, FoldedState> folded = new(StringComparer.Ordinal);
      foreach (ActionLogEntry actionLogEntry in Entries)
      {
        if (actionLogEntry.Sequence > sequence)
        {
          break;
        }

        if (storeId is not null && !string.Equals(actionLogEntry.StoreId, storeId, StringComparison.Ordinal))
        {
          continue;
        }

        Note(folded, actionLogEntry);
      }

      return Order(folded.Values);
    }
  }

  public bool TryGetEntry(long sequence, out ActionLogEntry? actionLogEntry)
  {
    lock (Sync)
    {
      foreach (ActionLogEntry candidateActionLogEntry in Entries)
      {
        if (candidateActionLogEntry.Sequence == sequence)
        {
          actionLogEntry = candidateActionLogEntry;
          return true;
        }
      }
    }

    actionLogEntry = null;
    return false;
  }

  public bool TryGetPreviousSnapshot(string stateTypeName, long sequence, out FoldedState? foldedState)
  {
    ArgumentNullException.ThrowIfNull(stateTypeName);
    foldedState = null;
    if (stateTypeName.Length == 0)
    {
      return false;
    }

    lock (Sync)
    {
      string? storeId = StoreIdOf(sequence);
      if (storeId is null)
      {
        return false;
      }

      foreach (ActionLogEntry actionLogEntry in Entries)
      {
        if (actionLogEntry.Sequence >= sequence)
        {
          break;
        }

        if (!string.Equals(actionLogEntry.StoreId, storeId, StringComparison.Ordinal))
        {
          continue;
        }

        if (!string.Equals(actionLogEntry.StateTypeName, stateTypeName, StringComparison.Ordinal))
        {
          continue;
        }

        if (string.IsNullOrEmpty(actionLogEntry.SnapshotJson))
        {
          continue;
        }

        foldedState = ToFolded(actionLogEntry);
      }
    }

    return foldedState is not null;
  }

  public void Add(ActionLogEntry actionLogEntry)
  {
    ArgumentNullException.ThrowIfNull(actionLogEntry);
    Action? changed = null;
    lock (Sync)
    {
      ActionLogEntry storedActionLogEntry = WithSequence(actionLogEntry);
      if (Paused)
      {
        Pending.Add(storedActionLogEntry);
        Trim(Pending);
      }
      else
      {
        AppendVisible(storedActionLogEntry);
        changed = Changed;
      }
    }

    changed?.Invoke();
  }

  public void SetPaused(bool paused)
  {
    Action? changed = null;
    lock (Sync)
    {
      if (Paused != paused)
      {
        Paused = paused;
        changed = Changed;
      }

      if (!paused && Pending.Count > 0)
      {
        foreach (ActionLogEntry actionLogEntry in Pending)
        {
          Entries.Add(actionLogEntry);
          Note(LatestByStoreAndState, actionLogEntry);
        }

        Pending.Clear();
        Trim(Entries);
        changed = Changed;
      }
    }

    changed?.Invoke();
  }

  public void Clear(bool raiseChanged)
  {
    Action? changed = null;
    lock (Sync)
    {
      bool hadAny = Entries.Count > 0 || Pending.Count > 0;
      Entries.Clear();
      Pending.Clear();
      LatestByStoreAndState.Clear();
      if (raiseChanged && hadAny)
      {
        changed = Changed;
      }
    }

    changed?.Invoke();
  }

  private ActionLogEntry WithSequence(ActionLogEntry actionLogEntry)
  {
    long sequence = NextSequence;
    NextSequence++;
    return new ActionLogEntry
    {
      Sequence = sequence,
      Name = actionLogEntry.Name,
      ActionName = actionLogEntry.ActionName,
      StateTypeName = actionLogEntry.StateTypeName,
      Status = actionLogEntry.Status,
      DurationMilliseconds = actionLogEntry.DurationMilliseconds,
      StartTimeUtc = actionLogEntry.StartTimeUtc,
      SpanId = actionLogEntry.SpanId,
      SnapshotJson = actionLogEntry.SnapshotJson,
      SnapshotKind = actionLogEntry.SnapshotKind,
      SnapshotTruncated = actionLogEntry.SnapshotTruncated,
      Kind = actionLogEntry.Kind,
      StoreId = actionLogEntry.StoreId,
      Render = actionLogEntry.Render,
      Runtime = actionLogEntry.Runtime,
      Attributes = actionLogEntry.Attributes
    };
  }

  private void AppendVisible(ActionLogEntry actionLogEntry)
  {
    Entries.Add(actionLogEntry);
    Note(LatestByStoreAndState, actionLogEntry);
    Trim(Entries);
  }

  private IReadOnlyList<FoldedState> FoldStoreLocked(string storeId)
  {
    List<FoldedState> folded = [];
    foreach (KeyValuePair<string, FoldedState> keyValuePair in LatestByStoreAndState)
    {
      if (string.Equals(StoreIdFromKey(keyValuePair.Key), storeId, StringComparison.Ordinal))
      {
        folded.Add(keyValuePair.Value);
      }
    }

    return Order(folded);
  }

  private Dictionary<string, StoreWork> CollectStores()
  {
    Dictionary<string, StoreWork> stores = new(StringComparer.Ordinal);
    foreach (ActionLogEntry actionLogEntry in Entries)
    {
      Touch(stores, actionLogEntry.StoreId, actionLogEntry.Render, actionLogEntry.Sequence);
    }

    foreach (KeyValuePair<string, FoldedState> keyValuePair in LatestByStoreAndState)
    {
      Touch(stores, keyValuePair.Value.StoreId, keyValuePair.Value.Render, keyValuePair.Value.Sequence);
    }

    return stores;
  }

  private static void Touch(Dictionary<string, StoreWork> stores, string storeId, string render, long sequence)
  {
    if (!stores.TryGetValue(storeId, out StoreWork? storeWork))
    {
      stores[storeId] = new StoreWork(storeId, render, sequence);
      return;
    }

    if (sequence < storeWork.FirstSequence)
    {
      storeWork.FirstSequence = sequence;
    }

    if (sequence >= storeWork.LatestSequence)
    {
      storeWork.LatestSequence = sequence;
      if (render.Length > 0)
      {
        storeWork.Render = render;
      }
    }
  }

  private static StoreSummary[] OrderStores(Dictionary<string, StoreWork> stores) =>
    stores.Values
      .OrderByDescending(storeWork => storeWork.FirstSequence)
      .ThenBy(storeWork => storeWork.StoreId, StringComparer.Ordinal)
      .Select(storeWork => new StoreSummary
      {
        StoreId = storeWork.StoreId,
        Render = storeWork.Render,
        LatestSequence = storeWork.LatestSequence
      })
      .ToArray();

  private string? StoreIdOf(long sequence)
  {
    foreach (ActionLogEntry actionLogEntry in Entries)
    {
      if (actionLogEntry.Sequence == sequence)
      {
        return actionLogEntry.StoreId;
      }
    }

    return null;
  }

  private static string StoreIdFromKey(string key)
  {
    int split = key.IndexOf('\n');
    return split < 0 ? key : key[..split];
  }

  private static void Note(Dictionary<string, FoldedState> folded, ActionLogEntry actionLogEntry)
  {
    if (actionLogEntry.StateTypeName.Length == 0 || string.IsNullOrEmpty(actionLogEntry.SnapshotJson))
    {
      return;
    }

    folded[actionLogEntry.StoreId + "\n" + actionLogEntry.StateTypeName] = ToFolded(actionLogEntry);
  }

  private static FoldedState ToFolded(ActionLogEntry actionLogEntry) =>
    new()
    {
      StateTypeName = actionLogEntry.StateTypeName,
      Sequence = actionLogEntry.Sequence,
      Json = actionLogEntry.SnapshotJson ?? "",
      Truncated = actionLogEntry.SnapshotTruncated,
      StoreId = actionLogEntry.StoreId,
      Render = actionLogEntry.Render
    };

  private static FoldedState[] Order(IEnumerable<FoldedState> folded) =>
    folded.OrderBy(foldedState => foldedState.StateTypeName, StringComparer.Ordinal).ToArray();

  private sealed class StoreWork(string storeId, string render, long sequence)
  {
    public string StoreId { get; } = storeId;

    public string Render { get; set; } = render;

    public long FirstSequence { get; set; } = sequence;

    public long LatestSequence { get; set; } = sequence;
  }

  private static bool Trim(List<ActionLogEntry> entries)
  {
    int overflow = entries.Count - MaxEntries;
    if (overflow > 0)
    {
      entries.RemoveRange(0, overflow);
      return true;
    }

    return false;
  }
}
