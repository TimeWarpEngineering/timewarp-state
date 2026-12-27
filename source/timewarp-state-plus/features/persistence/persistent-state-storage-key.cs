#region Purpose
// Resolves browser-storage keys for [PersistentState] types.
#endregion

#region Design
// Reads and writes use Type.FullName so states with the same simple name cannot share a slot.
#endregion

namespace TimeWarp.Features.Persistence;

internal static class PersistentStateStorageKey
{
  public static string ForState(Type stateType)
  {
    ArgumentNullException.ThrowIfNull(stateType);
    return stateType.FullName ??
      throw new InvalidOperationException("The type provided has a null full name, which is not supported for persistence operations.");
  }
}
