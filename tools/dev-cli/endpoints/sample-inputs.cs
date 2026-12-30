#region Purpose
// Select projects for verification and check mandatory inputs before building.
#endregion

#region Design
// Ordinary projects can move. The local-feed pair and trimmed publish have dedicated build steps.
#endregion

namespace DevCli;

internal static class SampleInputs
{
  internal const string Auto = "00-state-action-handler/auto/sample-00-auto/";
  internal const string Persistence = "05-persistence/wasm/sample-05-wasm/sample-05-wasm.csproj";

  internal static bool ShouldVerify(string relativePath)
  {
    string path = relativePath.Replace(Path.DirectorySeparatorChar, '/');
    return !path.StartsWith("netwasm/", StringComparison.OrdinalIgnoreCase)
      && !path.Split('/').Any(segment => segment is "bin" or "obj");
  }

  internal static string? Missing(string directory)
  {
    if (!Directory.Exists(directory))
    {
      return directory;
    }

    string[] required =
    [
      Auto + "sample-00-auto/sample-00-auto.csproj",
      Auto + "sample-00-auto-client/sample-00-auto-client.csproj",
      Persistence
    ];
    return required.Select(path => Path.Combine(directory, path)).FirstOrDefault(path => !File.Exists(path));
  }
}
