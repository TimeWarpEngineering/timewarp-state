#region Purpose
// Keeps local-feed restores out of the machine-wide NuGet global-packages folder.
#endregion

#region Design
// artifacts/nuget-packages is the only packages folder this repo restores into.
// nuget.config globalPackagesFolder and RestorePackagesPath both name it.
// Apply sets NUGET_PACKAGES for child dotnet processes that do not read the MSBuild property.
// The first Apply wins so a later call still remembers a shared cache the process inherited.
// The pack guard reads that shared cache (the default ~/.nuget/packages, plus a distinct
// inherited NUGET_PACKAGES) and never the isolated folder: a local-feed extract there is expected.
// A source that does not start with http:// or https:// is a local path.
// DeleteVersionFolders removes <lowercase id>/<version> under a packages folder.
// verify-samples calls it on the isolated folder before restoring sample 00 auto,
// because NuGet keeps a same-version extract and does not read the nupkg just packed.
// The SDK's local-tool resolver cache (~/.dotnet/toolResolverCache/1, or under DOTNET_CLI_HOME)
// is machine-wide and keyed by tool id and version only. Restore does not rewrite an entry it
// finds, so after one task worktree's isolated folder is deleted every other worktree gets
// "Run dotnet tool restore" for that tool. The first Apply prunes entries whose executable is gone;
// the next dotnet tool restore writes them again for the current folder. Pruning is best effort:
// a file it cannot read or write is left as it was.

// Best effort: a cache folder that cannot be listed is left for dotnet tool restore.
#endregion

namespace DevCli;

internal static class NuGetPackageIsolation
{
  private static Isolation? AppliedIsolation;

  internal readonly record struct Isolation(string IsolatedPackagesFolder, string? PreviousNuGetPackages);

  internal readonly record struct PoisonedCacheEntry(
    string PackageId,
    string Version,
    string MetadataPath,
    string Source);

  internal static Isolation Apply(string repoRoot)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    string isolated = IsolatedPackagesFolder(repoRoot);
    if (AppliedIsolation is Isolation existingIsolation && PathsEqual(existingIsolation.IsolatedPackagesFolder, isolated))
    {
      return existingIsolation;
    }

    string? previous = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
    Directory.CreateDirectory(isolated);
    Environment.SetEnvironmentVariable("NUGET_PACKAGES", isolated);
    PruneStaleToolResolverEntries(ToolResolverCacheFolder());
    Isolation isolation = new(isolated, previous);
    AppliedIsolation = isolation;
    return isolation;
  }

  internal static string ToolResolverCacheFolder()
  {
    string? cliHome = Environment.GetEnvironmentVariable("DOTNET_CLI_HOME");
    string home = string.IsNullOrWhiteSpace(cliHome)
      ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
      : cliHome;
    return Path.Combine(home, ".dotnet", "toolResolverCache", "1");
  }

  internal static IReadOnlyList<string> PruneStaleToolResolverEntries(string cacheFolder)
  {
    if (string.IsNullOrWhiteSpace(cacheFolder) || !Directory.Exists(cacheFolder))
    {
      return [];
    }

    List<string> pruned = [];
    try
    {
      foreach (string entryFile in Directory.EnumerateFiles(cacheFolder))
      {
        if (TryPruneToolResolverFile(entryFile))
        {
          pruned.Add(entryFile);
        }
      }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
    }

    return pruned;
  }

  internal static string MachineGlobalPackagesFolder()
  {
    string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    return Path.Combine(profile, ".nuget", "packages");
  }

  internal static IReadOnlyList<string> SharedCacheFolders(Isolation isolation)
  {
    List<string> folders = [];
    AddSharedFolder(folders, MachineGlobalPackagesFolder(), isolation.IsolatedPackagesFolder);
    if (!string.IsNullOrWhiteSpace(isolation.PreviousNuGetPackages))
    {
      AddSharedFolder(
        folders,
        Path.GetFullPath(isolation.PreviousNuGetPackages),
        isolation.IsolatedPackagesFolder);
    }

    return folders;
  }

  internal static IReadOnlyList<PoisonedCacheEntry> FindPoisonedEntries(
    IEnumerable<string> globalPackagesFolders,
    string version,
    IEnumerable<string> packageIds)
  {
    List<PoisonedCacheEntry> found = [];
    foreach (string folder in globalPackagesFolders)
    {
      found.AddRange(FindPoisonedEntries(folder, version, packageIds));
    }

    return found;
  }

  internal static IReadOnlyList<PoisonedCacheEntry> FindPoisonedEntries(
    string globalPackagesFolder,
    string version,
    IEnumerable<string> packageIds)
  {
    if (string.IsNullOrWhiteSpace(version) || !Directory.Exists(globalPackagesFolder))
    {
      return [];
    }

    List<PoisonedCacheEntry> found = [];
    foreach (string packageId in packageIds.Distinct(StringComparer.Ordinal))
    {
      if (string.IsNullOrWhiteSpace(packageId))
      {
        continue;
      }

      string? versionFolder = FindVersionFolder(
        Path.Combine(globalPackagesFolder, packageId.ToLowerInvariant()),
        version);
      if (versionFolder is null)
      {
        continue;
      }

      string metadataPath = Path.Combine(versionFolder, ".nupkg.metadata");
      if (!File.Exists(metadataPath))
      {
        continue;
      }

      if (!TryReadSource(metadataPath, out string source))
      {
        found.Add(new PoisonedCacheEntry(packageId, version, metadataPath, source));
        continue;
      }

      if (!IsRemotePackageSource(source))
      {
        found.Add(new PoisonedCacheEntry(packageId, version, metadataPath, source));
      }
    }

    return found;
  }

  internal static bool IsRemotePackageSource(string source)
  {
    if (string.IsNullOrWhiteSpace(source))
    {
      return false;
    }

    return source.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
      || source.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
  }

  internal static string? ReadProductVersion(string repoRoot)
  {
    string propsPath = Path.Combine(repoRoot, "source", "Directory.Build.props");
    if (!File.Exists(propsPath))
    {
      return null;
    }

    System.Xml.Linq.XDocument documentXDocument = System.Xml.Linq.XDocument.Load(propsPath);
    string? value = documentXDocument.Descendants("Version").FirstOrDefault()?.Value.Trim();
    return string.IsNullOrWhiteSpace(value) ? null : value;
  }

  internal static string? ReadPackageId(string projectPath)
  {
    System.Xml.Linq.XDocument documentXDocument = System.Xml.Linq.XDocument.Load(projectPath);
    string? packageId = documentXDocument.Descendants("PackageId").FirstOrDefault()?.Value.Trim();
    return string.IsNullOrWhiteSpace(packageId) ? null : packageId;
  }

  internal static string FormatFailure(PoisonedCacheEntry poisonedCacheEntry)
  {
    return
      $"Global NuGet cache entry for {poisonedCacheEntry.PackageId} {poisonedCacheEntry.Version} came from a local source."
      + $"{Environment.NewLine}  {poisonedCacheEntry.MetadataPath}"
      + $"{Environment.NewLine}  source: {poisonedCacheEntry.Source}"
      + $"{Environment.NewLine}  Delete that version folder so other repos do not restore the local pack.";
  }

  internal static IReadOnlyList<string> DeleteVersionFolders(
    string packagesFolder,
    string version,
    IEnumerable<string> packageIds)
  {
    if (string.IsNullOrWhiteSpace(version)
      || string.IsNullOrWhiteSpace(packagesFolder)
      || !Directory.Exists(packagesFolder))
    {
      return [];
    }

    List<string> deleted = [];
    foreach (string packageId in packageIds.Distinct(StringComparer.OrdinalIgnoreCase))
    {
      if (string.IsNullOrWhiteSpace(packageId))
      {
        continue;
      }

      string? versionFolder = FindVersionFolder(
        Path.Combine(packagesFolder, packageId.ToLowerInvariant()),
        version);
      if (versionFolder is null)
      {
        continue;
      }

      Directory.Delete(versionFolder, recursive: true);
      deleted.Add(versionFolder);
    }

    return deleted;
  }

  internal static int ReportPoisonedEntries(
    IReadOnlyList<PoisonedCacheEntry> entries,
    Action<string> writeError)
  {
    if (entries.Count == 0)
    {
      return 0;
    }

    foreach (PoisonedCacheEntry poisonedCacheEntry in entries)
    {
      writeError(FormatFailure(poisonedCacheEntry));
    }

    return 1;
  }

  private static string IsolatedPackagesFolder(string repoRoot)
  {
    return Path.GetFullPath(Path.Combine(repoRoot, "artifacts", "nuget-packages"));
  }

  private static void AddSharedFolder(List<string> folders, string candidate, string isolated)
  {
    string full = Path.GetFullPath(candidate);
    if (PathsEqual(full, isolated))
    {
      return;
    }

    foreach (string existing in folders)
    {
      if (PathsEqual(existing, full))
      {
        return;
      }
    }

    folders.Add(full);
  }

  private static string? FindVersionFolder(string packageFolder, string version)
  {
    if (!Directory.Exists(packageFolder))
    {
      return null;
    }

    foreach (string candidate in Directory.EnumerateDirectories(packageFolder))
    {
      if (string.Equals(Path.GetFileName(candidate), version, StringComparison.OrdinalIgnoreCase))
      {
        return candidate;
      }
    }

    return null;
  }

  private static bool TryPruneToolResolverFile(string entryFile)
  {
    try
    {
      byte[] content = File.ReadAllBytes(entryFile);
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(content);
      if (jsonDocument.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array)
      {
        return false;
      }

      List<System.Text.Json.JsonElement> kept = [];
      int total = 0;
      foreach (System.Text.Json.JsonElement entry in jsonDocument.RootElement.EnumerateArray())
      {
        total++;
        if (!IsStaleToolResolverEntry(entry))
        {
          kept.Add(entry);
        }
      }

      if (kept.Count == total)
      {
        return false;
      }

      if (kept.Count == 0)
      {
        File.Delete(entryFile);
        return true;
      }

      string temporary = entryFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
      using (FileStream fileStream = File.Create(temporary))
      using (System.Text.Json.Utf8JsonWriter utf8JsonWriter = new(fileStream))
      {
        utf8JsonWriter.WriteStartArray();
        foreach (System.Text.Json.JsonElement entry in kept)
        {
          entry.WriteTo(utf8JsonWriter);
        }

        utf8JsonWriter.WriteEndArray();
      }

      File.Move(temporary, entryFile, overwrite: true);
      return true;
    }
    catch (Exception exception) when (exception is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
    {
      return false;
    }
  }

  private static bool IsStaleToolResolverEntry(System.Text.Json.JsonElement entry)
  {
    if (entry.ValueKind != System.Text.Json.JsonValueKind.Object
      || !entry.TryGetProperty("PathToExecutable", out System.Text.Json.JsonElement pathProperty)
      || pathProperty.ValueKind != System.Text.Json.JsonValueKind.String)
    {
      return false;
    }

    string? path = pathProperty.GetString();
    return !string.IsNullOrWhiteSpace(path) && !File.Exists(path);
  }

  private static bool TryReadSource(string metadataPath, out string source)
  {
    try
    {
      using FileStream fileStream = File.OpenRead(metadataPath);
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(fileStream);
      if (!jsonDocument.RootElement.TryGetProperty("source", out System.Text.Json.JsonElement sourceProperty)
        || sourceProperty.ValueKind != System.Text.Json.JsonValueKind.String)
      {
        source = "(metadata has no string source)";
        return false;
      }

      source = sourceProperty.GetString() ?? "";
      return true;
    }
    catch (Exception exception) when (exception is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
    {
      source = $"(unreadable metadata: {exception.Message})";
      return false;
    }
  }

  private static bool PathsEqual(string left, string right)
  {
    StringComparison stringComparison = OperatingSystem.IsWindows()
      ? StringComparison.OrdinalIgnoreCase
      : StringComparison.Ordinal;
    return string.Equals(TrimPath(left), TrimPath(right), stringComparison);
  }

  private static string TrimPath(string path)
  {
    return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
  }
}
