#region Purpose
// Marks a state class for automatic persistence and says where it is stored (PersistentStateMethod).
#endregion

#region Design
// TimeWarp.State.Plus uses PersistentStateStorageKey for both reads and writes.
// Both use TimeWarpStateOptions.JsonSerializerOptions.
#endregion

namespace TimeWarp.Features.Persistence;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class PersistentStateAttribute
(
  PersistentStateMethod PersistentStateMethod
) : Attribute
{
  public readonly PersistentStateMethod PersistentStateMethod = PersistentStateMethod;
}
