#region Purpose
// Assign unique subscription ids to components and inputs that share a type name.
#endregion

#region Design
// Closed generic types share a display name. Use the atomic update result from one counter per name.
#endregion

namespace TimeWarp.State;

internal static class ComponentId
{
  private static readonly ConcurrentDictionary<string, int> InstanceCounts = new();

  internal static string Next(string name)
  {
    int count = InstanceCounts.AddOrUpdate(name, 1, static (_, value) => value + 1);
    return $"{name}-{count}";
  }
}
