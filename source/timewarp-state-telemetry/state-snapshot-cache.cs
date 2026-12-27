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
  private readonly ConcurrentDictionary<string, string> LastJsonByStateTypeName = new();

  internal void Remove(string stateTypeName) => LastJsonByStateTypeName.TryRemove(stateTypeName, out _);

  public SnapshotChange Record(string stateTypeName, string json)
  {
    ArgumentException.ThrowIfNullOrEmpty(stateTypeName);
    ArgumentNullException.ThrowIfNull(json);

    if (!LastJsonByStateTypeName.TryGetValue(stateTypeName, out string? lastJson))
    {
      LastJsonByStateTypeName[stateTypeName] = json;
      return SnapshotChange.Initial;
    }

    if (string.Equals(lastJson, json, StringComparison.Ordinal))
    {
      return SnapshotChange.Unchanged;
    }

    LastJsonByStateTypeName[stateTypeName] = json;
    return SnapshotChange.Changed;
  }
}

public enum SnapshotChange
{
  Initial = 0,

  Changed = 1,

  Unchanged = 2
}
