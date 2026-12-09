#region Purpose
// Finds the repository root from a test output directory.
#endregion

#region Design
// Walks parents for timewarp-state.slnx so tests can find the repository root.
#endregion

namespace TimeWarp.State.DevTools.Tests;

static class RepoPaths
{
  public static string Root()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-state.slnx")))
      {
        return directoryInfo.FullName;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Repository root not found from " + AppContext.BaseDirectory);
  }
}
