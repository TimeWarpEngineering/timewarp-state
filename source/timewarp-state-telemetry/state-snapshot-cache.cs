#region Purpose
// Per-scope last-JSON cache so diffs are string compares, not property walks.
#endregion

#region Design
// Scoped to match IStore (one Blazor Server circuit). Keys are Type.FullName, never
// AssemblyQualifiedName. First JSON for a state type is the full snapshot; later unequal
// JSON is a diff event; equal JSON emits nothing.
// A removal clears the cached JSON for that type so the next capture starts with a full snapshot.
#endregion

namespace TimeWarp.State.Telemetry;

public sealed class StateSnapshotCache
{
  private readonly ConcurrentDictionary<string, Snapshot> LastJsonByStateTypeName = new();

  internal void Remove(string stateTypeName) => LastJsonByStateTypeName.TryRemove(stateTypeName, out _);

  private sealed class Snapshot(Type? stateType, string json)
  {
    internal Type? StateType { get; } = stateType;
    internal string Json { get; } = json;
  }

  internal IEnumerable<string> RemoveMissing(IStore store, Type? enclosingStateType)
  {
    foreach (var keyValuePair in LastJsonByStateTypeName)
    {
      if (keyValuePair.Value.StateType is Type stateType && stateType != enclosingStateType &&
          store.FindState(stateType) is null && LastJsonByStateTypeName.TryRemove(keyValuePair))
      {
        yield return keyValuePair.Key;
      }
    }
  }

  public SnapshotChange Record(string stateTypeName, string json) => Record(stateTypeName, json, null);

  internal SnapshotChange Record(string stateTypeName, string json, Type? stateType)
  {
    ArgumentException.ThrowIfNullOrEmpty(stateTypeName);
    ArgumentNullException.ThrowIfNull(json);

    LastJsonByStateTypeName.TryGetValue(stateTypeName, out Snapshot? previousSnapshot);
    bool unchanged = string.Equals(previousSnapshot?.Json, json, StringComparison.Ordinal);
    stateType ??= previousSnapshot?.StateType;
    if (!unchanged || stateType != previousSnapshot?.StateType)
    {
      LastJsonByStateTypeName[stateTypeName] = new Snapshot(stateType, json);
    }

    if (previousSnapshot is null) return SnapshotChange.Initial;
    return unchanged ? SnapshotChange.Unchanged : SnapshotChange.Changed;
  }
}

public enum SnapshotChange
{
  Initial = 0,

  Changed = 1,

  Unchanged = 2
}
