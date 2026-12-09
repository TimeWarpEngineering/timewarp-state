#region Purpose
// Test-only Initialize for ThemeState.
#endregion

#region Design
// Initialize is guarded by ThrowIfNotTestAssembly.

// Use in Tests ONLY, to initialize the State
#endregion

namespace TimeWarp.Features.Theme;

public partial class ThemeState
{
  public void Initialize(Theme currentTheme)
  {
    ThrowIfNotTestAssembly(Assembly.GetCallingAssembly());
    CurrentTheme = currentTheme;
  }
}
