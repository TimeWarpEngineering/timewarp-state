#region Purpose
// Process-wide opt-in that allows test-only state entry points.
#endregion

#region Design
// ThrowIfNotTestAssembly reads AllowTestAccess and nothing else.
// Enable() is the contract a test host calls. Reset() is internal so unit tests
// can isolate the flag; production hosts call Enable() only.

// Opts this process in to test-only state entry points.
// Gets a value indicating whether test-only state entry points are allowed.
// Allows test-only state entry points for this process.
#endregion

namespace TimeWarp.State;

public static class StateTestOptions
{
  public static bool AllowTestAccess { get; private set; }

  public static void Enable() => AllowTestAccess = true;

  internal static void Reset() => AllowTestAccess = false;
}
