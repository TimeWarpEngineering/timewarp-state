#region Purpose
// Process-wide registry of the State manifests the inspected apps posted, one per assembly.
#endregion

#region Design
// A singleton like InspectorLog, so the ingest request and every circuit see the same list. The latest manifest
// for an assembly name replaces the earlier one, so a restarted app does not pile up duplicates. The count is
// capped because the input is untrusted: past MaxAssemblies a new assembly name is refused, while an assembly
// already known can still be replaced. Changed is raised outside the lock, and only when something changed. SetAll
// stores a whole ingest request under one lock and raises Changed once, so a request does not re-render N times.
// The manifests are read-only data: nothing here dispatches an action in the inspected app.

// Stores manifest, replacing any manifest for the same assembly name.
// A parsed manifest.
// False when the assembly is new and MaxAssemblies is reached.
// Stores each manifest in manifests as Set does, and raises
// Changed at most once for the whole batch.
// Parsed manifests, applied in order.
// How many were stored. A new assembly past MaxAssemblies is not.
#endregion

namespace TimeWarp.State.DevTools;

public sealed class InspectorManifest
{
  public const int MaxAssemblies = 64;

  private readonly object Sync = new();
  private readonly Dictionary<string, StateManifest> ByAssembly = new(StringComparer.Ordinal);

  public event Action? Changed;

  public bool Set(StateManifest stateManifest)
  {
    ArgumentNullException.ThrowIfNull(stateManifest);
    Action? changed;
    lock (Sync)
    {
      if (!ByAssembly.ContainsKey(stateManifest.AssemblyName) && ByAssembly.Count >= MaxAssemblies)
      {
        return false;
      }

      ByAssembly[stateManifest.AssemblyName] = stateManifest;
      changed = Changed;
    }

    changed?.Invoke();
    return true;
  }

  public int SetAll(IEnumerable<StateManifest> manifests)
  {
    ArgumentNullException.ThrowIfNull(manifests);
    int stored = 0;
    Action? changed;
    lock (Sync)
    {
      foreach (StateManifest stateManifest in manifests)
      {
        ArgumentNullException.ThrowIfNull(stateManifest, nameof(manifests));
        if (!ByAssembly.ContainsKey(stateManifest.AssemblyName) && ByAssembly.Count >= MaxAssemblies)
        {
          continue;
        }

        ByAssembly[stateManifest.AssemblyName] = stateManifest;
        stored++;
      }

      changed = stored > 0 ? Changed : null;
    }

    changed?.Invoke();
    return stored;
  }

  public IReadOnlyList<StateManifest> Snapshot()
  {
    lock (Sync)
    {
      return ByAssembly.Values.OrderBy(stateManifest => stateManifest.AssemblyName, StringComparer.Ordinal).ToArray();
    }
  }
}
