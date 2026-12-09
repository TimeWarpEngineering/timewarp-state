#region Purpose
// Test-only Initialize for CloneableState.
#endregion

#region Design
// Initialize(count) is test-only, guarded by ThrowIfNotTestAssembly.

// Use in Tests ONLY, to initialize the State
#endregion

namespace Test.App.Client.Features.CloneTest;

public partial class CloneableState
{
  public void Initialize(int count)
  {
    ThrowIfNotTestAssembly(Assembly.GetCallingAssembly());
    Count = count;
  }
}
