#region Purpose
// Per-clone identity map so cycles and shared references stay one instance.
#endregion

#region Design
// Reference equality, allocated by the caller for one clone and discarded with it. No pool and no lock: a clone
// must stay non-blocking on single-threaded browser WebAssembly. The generated cloner inserts an instance before
// copying its members.
#endregion

namespace TimeWarp.Features.Cloning;

public sealed class CloneMap
{
  private readonly Dictionary<object, object> Visited = new(ReferenceEqualityComparer.Instance);

  public bool TryGet<T>(object source, out T? existing)
    where T : class
  {
    ArgumentNullException.ThrowIfNull(source);
    if (Visited.TryGetValue(source, out object? found) && found is T typed)
    {
      existing = typed;
      return true;
    }

    existing = null;
    return false;
  }

  public void Add(object source, object clone)
  {
    ArgumentNullException.ThrowIfNull(source);
    ArgumentNullException.ThrowIfNull(clone);
    Visited.Add(source, clone);
  }
}
