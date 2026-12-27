#region Purpose
// Check the files shipped in each package before reading the contents of its web assets.
#endregion

#region Design
// Only the SDK fingerprint varies within an asset path. Keep library and web files scoped
// to their own package so adding a file to one does not permit it in the others.
#endregion

namespace TimeWarp.State.Packaging.Tests;

internal static class PackageFiles
{
  internal const string BlazorModuleScript = ".lib.module.js";
  private const string PlusModulePrefix = "staticwebassets/TimeWarp.State.Plus.";
  internal const string PlusDocumentTitleScript = "document-title.js";
  internal const string PlusDownloadFileScript = "download-file.js";

  internal static void AssertLayout(string packageId, string[] entries)
  {
    string assembly = packageId == "TimeWarp.State.Plus" ? "timewarp-state-plus" : packageId;
    string dll = $"lib/net11.0/{assembly}.dll";
    HashSet<string> allowed = new(StringComparer.Ordinal)
    {
      "_rels/.rels",
      "[Content_Types].xml",
      "package/services/metadata/core-properties/nuget.psmdcp",
      $"{packageId}.nuspec",
      "logo.png",
      "readme.md",
      dll,
      $"lib/net11.0/{assembly}.xml"
    };

    if (packageId is "TimeWarp.State.Blazor" or "TimeWarp.State.Plus")
    {
      allowed.Add("build/Microsoft.AspNetCore.StaticWebAssets.targets");
      allowed.Add($"build/{packageId}.PackageAssets.json");
      allowed.Add($"build/{packageId}.targets");
      allowed.Add($"buildMultiTargeting/{packageId}.targets");
      allowed.Add($"buildTransitive/{packageId}.targets");
    }

    entries.ShouldContain(dll);
    switch (packageId)
    {
      case "TimeWarp.State":
        string[] analyzers =
        [
          "analyzers/dotnet/cs/timewarp-state-analyzer.dll",
          "analyzers/dotnet/cs/timewarp-state-analyzer-code-fixes.dll",
          "analyzers/dotnet/cs/timewarp-state-source-generator.dll"
        ];
        foreach (string analyzer in analyzers)
        {
          entries.ShouldContain(analyzer);
          allowed.Add(analyzer);
        }
        break;

      case "TimeWarp.State.Blazor":
        allowed.UnionWith([
          "staticwebassets/js/TimeWarp.State.Blazor.lib.module.js.map",
          "staticwebassets/js/constants.js",
          "staticwebassets/js/constants.js.map",
          "staticwebassets/js/logger.js",
          "staticwebassets/js/logger.js.map",
          "staticwebassets/js/timewarp-state.js",
          "staticwebassets/js/timewarp-state.js.map"
        ]);
        break;

      case "TimeWarp.State.Plus":
        allowed.Add($"staticwebassets/js/{PlusDocumentTitleScript}");
        allowed.Add($"staticwebassets/js/{PlusDownloadFileScript}");
        break;

      case "TimeWarp.State.Policies":
      case "TimeWarp.State.Telemetry":
      case "TimeWarp.State.DevTools.Export":
      case "TimeWarp.State.DevTools.Wasm":
        break;

      default:
        throw new InvalidOperationException($"no expected layout for {packageId}");
    }

    foreach (string entry in entries)
    {
      (allowed.Contains(entry) || IsFingerprintAsset(packageId, entry))
        .ShouldBeTrue($"{packageId} contains unexpected file {entry}.");
    }
  }

  internal static bool IsFingerprintAsset(string packageId, string entry)
  {
    return packageId switch
    {
      "TimeWarp.State.Blazor" => Matches("staticwebassets/js/TimeWarp.State.Blazor.", BlazorModuleScript),
      "TimeWarp.State.Plus" => Matches(PlusModulePrefix, ".bundle.scp.css")
        || Matches(PlusModulePrefix, BlazorModuleScript),
      _ => false
    };

    bool Matches(string prefix, string suffix)
    {
      const int fingerprintLength = 10;
      return entry.Length == prefix.Length + fingerprintLength + suffix.Length
        && entry.StartsWith(prefix, StringComparison.Ordinal)
        && entry.EndsWith(suffix, StringComparison.Ordinal)
        && !entry.AsSpan(prefix.Length, fingerprintLength).ContainsAnyExcept("abcdefghijklmnopqrstuvwxyz0123456789");
    }
  }
}
