#region Purpose
// Opens every nupkg from dev pack and fails on missing required entries or unexpected files.
#endregion

#region Design
// dev pack runs this project after the nuspec allow-list. dev test does not, because the
// workflow tests before any pack and an empty feed would fail the suite for the wrong reason.
// Package id comes from the nuspec, not the prerelease file name. Zip paths are normalized to
// forward slashes. Static web assets must pair the script with its BasePath on one element or
// JSON object. A file that merely mentions both strings is not that pair. TimeWarp.State.Blazor
// keeps _content/TimeWarp.State (the SDK default would be _content/TimeWarp.State.Blazor).
// Blazor must not give consumers a tsconfig.json or ship TypeScript source or declaration files.
// Its JavaScript maps embed the source text so browser debuggers can display it.
// TimeWarp.State.Plus must pair document-title.js, download-file.js and the fingerprinted
// TimeWarp.State.Plus.lib.module.js initializer with _content/TimeWarp.State.Plus.
// JSON pairing reads static web asset manifests only: build/, buildTransitive/, and
// names ending in .PackageAssets.json. contentFiles tsconfig is JSONC and is not parsed.
// Analyzer and source-generator assemblies are packed inside TimeWarp.State under analyzers/dotnet/cs.
// The Blazor module is fingerprinted in the nupkg (a hash sits before .lib.module.js), so the
// assertion is that suffix plus BasePath _content/TimeWarp.State on the same asset object.
#endregion

namespace TimeWarp.State.Packaging.Tests;

public class NupkgContent_Should_
{
  private const string BlazorContentBase = "_content/TimeWarp.State";
  private const string PlusContentBase = "_content/TimeWarp.State.Plus";

  public static void MatchTheLayoutOfEveryPackedNupkg()
  {
    string repoRoot = FindRepoRoot();
    string feed = Path.Combine(repoRoot, "artifacts", "packages");
    Directory.Exists(feed).ShouldBeTrue($"dev pack did not create {feed}.");

    string[] nupkgPaths = Directory
      .GetFiles(feed, "*.nupkg")
      .Where(path => path.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
      .OrderBy(path => path, StringComparer.Ordinal)
      .ToArray();

    nupkgPaths.ShouldNotBeEmpty("dev pack produced no .nupkg files.");

    foreach (string nupkgPath in nupkgPaths)
    {
      using ZipArchive zipArchive = ZipFile.OpenRead(nupkgPath);
      string packageId = ReadPackageId(zipArchive);
      string[] entries = zipArchive.Entries
        .Select(zipArchiveEntry => Normalize(zipArchiveEntry.FullName))
        .Where(path => path.Length > 0 && !path.EndsWith('/'))
        .ToArray();

      AssertLayout(packageId, zipArchive, entries);
      foreach (ZipArchiveEntry dllZipArchiveEntry in zipArchive.Entries.Where(zipArchiveEntry => zipArchiveEntry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
      {
        PackageSymbols.AssertEmbeddedSymbols(dllZipArchiveEntry, repoRoot);
      }
    }
  }

  public static void IgnoreACommentInContentFilesTsconfig()
  {
    using ZipArchive zipArchive = Archive(
      ("contentFiles/any/net11.0/tsconfig.json", """{ /* comment */ "compilerOptions": {} }"""));

    HasAssetPair(zipArchive, PackageFiles.PlusDocumentTitleScript, PlusContentBase).ShouldBeFalse();
  }

  public static void PairAManifestWhenThePackageAlsoContainsJsonc()
  {
    using ZipArchive zipArchive = Archive(
      ("contentFiles/any/net11.0/tsconfig.json", """{ /* comment */ "compilerOptions": {} }"""),
      (
        "build/TimeWarp.State.Plus.PackageAssets.json",
        """
        {
          "Assets": {
            "staticwebassets/js/document-title.js": {
              "RelativePath": "js/document-title.js",
              "BasePath": "_content/TimeWarp.State.Plus"
            }
          }
        }
        """));

    HasAssetPair(zipArchive, PackageFiles.PlusDocumentTitleScript, PlusContentBase).ShouldBeTrue();
  }

  public static void FailPlusWhenDownloadFileIsMissing()
  {
    using ZipArchive zipArchive = Archive(
      ("staticwebassets/js/document-title.js", "script"),
      ("lib/net11.0/timewarp-state-plus.dll", "dll"),
      (
        "build/TimeWarp.State.Plus.PackageAssets.json",
        """
        {
          "Assets": {
            "staticwebassets/js/document-title.js": {
              "RelativePath": "js/document-title.js",
              "BasePath": "_content/TimeWarp.State.Plus"
            }
          }
        }
        """));
    string[] entries = zipArchive.Entries
      .Select(zipArchiveEntry => Normalize(zipArchiveEntry.FullName))
      .Where(path => path.Length > 0 && !path.EndsWith('/'))
      .ToArray();

    Should.Throw<ShouldAssertException>(() => AssertLayout("TimeWarp.State.Plus", zipArchive, entries));
  }

  public static void RejectAnExtraFileInAnOtherwiseValidPackage()
  {
    const string packageId = "TimeWarp.State.Telemetry";
    const string extra = "lib/net11.0/debug.json";
    using ZipArchive zipArchive = Archive(("lib/net11.0/TimeWarp.State.Telemetry.dll", "dll"), (extra, "{}"));

    ShouldAssertException shouldAssertException = Should.Throw<ShouldAssertException>(() =>
      AssertLayout(packageId, zipArchive, zipArchive.Entries.Select(zipArchiveEntry => zipArchiveEntry.FullName).ToArray()));
    shouldAssertException.Message.ShouldContain(packageId);
    shouldAssertException.Message.ShouldContain(extra);
  }

  public static void RestrictFingerprintsToTheExpectedAssetAndPackage()
  {
    const string module = "staticwebassets/js/TimeWarp.State.Blazor.abc123def4.lib.module.js";
    const string plusModule = "staticwebassets/TimeWarp.State.Plus.abc123def4.lib.module.js";
    const string bundle = "staticwebassets/TimeWarp.State.Plus.0123456789.bundle.scp.css";
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Blazor", module).ShouldBeTrue();
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Plus", plusModule).ShouldBeTrue();
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Blazor", plusModule).ShouldBeFalse();
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Plus", "staticwebassets/Other.abc123def4.lib.module.js").ShouldBeFalse();
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Plus", bundle).ShouldBeTrue();
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Plus", module).ShouldBeFalse();
    PackageFiles.IsFingerprintAsset("TimeWarp.State.Blazor", "staticwebassets/js/TimeWarp.State.Blazor.abc/23def4.lib.module.js").ShouldBeFalse();
  }

  private static ZipArchive Archive(params (string Path, string Text)[] files)
  {
    MemoryStream memoryStream = new();
    using (ZipArchive zipArchive = new(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
    {
      foreach ((string path, string text) in files)
      {
        ZipArchiveEntry zipArchiveEntry = zipArchive.CreateEntry(path);
        using Stream entryStream = zipArchiveEntry.Open();
        using StreamWriter streamWriter = new(entryStream);
        streamWriter.Write(text);
      }
    }

    memoryStream.Position = 0;
    return new ZipArchive(memoryStream, ZipArchiveMode.Read, leaveOpen: false);
  }

  private static void AssertLayout(string packageId, ZipArchive zipArchive, string[] entries)
  {
    PackageFiles.AssertLayout(packageId, entries);

    if (packageId == "TimeWarp.State.Blazor")
    {
      AssertBlazorSourceMaps(zipArchive);
      AssertStaticWebAsset(packageId, zipArchive, entries, PackageFiles.BlazorModuleScript, BlazorContentBase);
    }
    else if (packageId == "TimeWarp.State.Plus")
    {
      AssertStaticWebAsset(packageId, zipArchive, entries, PackageFiles.PlusDocumentTitleScript, PlusContentBase);
      AssertStaticWebAsset(packageId, zipArchive, entries, PackageFiles.PlusDownloadFileScript, PlusContentBase);
      string initializer = entries.Where(entry =>
        PackageFiles.IsFingerprintAsset(packageId, entry)
        && entry.EndsWith(PackageFiles.BlazorModuleScript, StringComparison.Ordinal)).ShouldHaveSingleItem();
      AssertStaticWebAsset(packageId, zipArchive, entries, initializer, PlusContentBase);
    }
  }

  private static void AssertBlazorSourceMaps(ZipArchive zipArchive)
  {
    ZipArchiveEntry[] maps = zipArchive.Entries
      .Where(zipArchiveEntry => zipArchiveEntry.FullName.EndsWith(".js.map", StringComparison.OrdinalIgnoreCase))
      .ToArray();
    maps.ShouldNotBeEmpty("Blazor scripts need source maps for debugging.");

    foreach (ZipArchiveEntry mapZipArchiveEntry in maps)
    {
      using Stream stream = mapZipArchiveEntry.Open();
      using JsonDocument jsonDocument = JsonDocument.Parse(stream);
      JsonElement root = jsonDocument.RootElement;
      root.TryGetProperty("sourcesContent", out JsonElement contents)
        .ShouldBeTrue($"{mapZipArchiveEntry.FullName} must embed its TypeScript sources.");
      contents.GetArrayLength().ShouldBeGreaterThan(0, mapZipArchiveEntry.FullName);
      contents.GetArrayLength().ShouldBe(root.GetProperty("sources").GetArrayLength(), mapZipArchiveEntry.FullName);
      foreach (JsonElement source in contents.EnumerateArray())
      {
        source.GetString().ShouldNotBeNullOrWhiteSpace(mapZipArchiveEntry.FullName);
      }
    }
  }

  private static void AssertStaticWebAsset(
    string packageId,
    ZipArchive zipArchive,
    string[] entries,
    string scriptName,
    string basePath)
  {
    entries.Any(entry =>
      entry.Contains("staticwebassets/", StringComparison.Ordinal)
      && entry.EndsWith(scriptName, StringComparison.Ordinal))
      .ShouldBeTrue($"{packageId} is missing a staticwebassets entry ending in {scriptName}.");
    HasAssetPair(zipArchive, scriptName, basePath)
      .ShouldBeTrue(PairFailure(packageId, scriptName, basePath, zipArchive));
  }

  private static string PairFailure(string packageId, string scriptName, string basePath, ZipArchive zipArchive)
  {
    string bases = string.Join(", ", ReadBasePaths(zipArchive).Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal));
    if (bases.Length == 0)
    {
      bases = "(none)";
    }

    return $"{packageId} has no {scriptName} asset paired with BasePath {basePath}. Base paths seen: {bases}.";
  }

  private static bool HasAssetPair(ZipArchive zipArchive, string scriptName, string basePath)
  {
    foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      string name = Normalize(zipArchiveEntry.FullName);
      if (IsStaticWebAssetManifest(name))
      {
        using Stream stream = zipArchiveEntry.Open();
        using JsonDocument jsonDocument = JsonDocument.Parse(stream);
        if (JsonHasPair(jsonDocument.RootElement, scriptName, basePath))
        {
          return true;
        }
      }
      else if (name.EndsWith(".props", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".targets", StringComparison.OrdinalIgnoreCase))
      {
        using Stream stream = zipArchiveEntry.Open();
        XDocument documentXDocument = XDocument.Load(stream);
        if (XmlHasPair(documentXDocument, scriptName, basePath))
        {
          return true;
        }
      }
    }

    return false;
  }

  private static bool IsStaticWebAssetManifest(string name)
  {
    if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    if (name.EndsWith(".PackageAssets.json", StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    int slash = name.LastIndexOf('/');
    string directory = slash < 0 ? "" : name[..slash];
    return directory.Equals("build", StringComparison.OrdinalIgnoreCase)
      || directory.Equals("buildTransitive", StringComparison.OrdinalIgnoreCase)
      || directory.EndsWith("/build", StringComparison.OrdinalIgnoreCase)
      || directory.EndsWith("/buildTransitive", StringComparison.OrdinalIgnoreCase);
  }

  private static bool JsonHasPair(JsonElement element, string scriptName, string basePath)
  {
    switch (element.ValueKind)
    {
      case JsonValueKind.Object:
        if (ObjectProvesPair(element, scriptName, basePath))
        {
          return true;
        }

        foreach (JsonProperty jsonProperty in element.EnumerateObject())
        {
          if (JsonHasPair(jsonProperty.Value, scriptName, basePath))
          {
            return true;
          }
        }

        return false;

      case JsonValueKind.Array:
        foreach (JsonElement item in element.EnumerateArray())
        {
          if (JsonHasPair(item, scriptName, basePath))
          {
            return true;
          }
        }

        return false;

      default:
        return false;
    }
  }

  private static bool ObjectProvesPair(JsonElement element, string scriptName, string basePath)
  {
    string? relativePath = ReadString(element, "RelativePath") ?? ReadString(element, "relativePath");
    string? declaredBase = ReadString(element, "BasePath") ?? ReadString(element, "basePath");
    if (relativePath is not null
      && declaredBase is not null
      && Normalize(relativePath).EndsWith(scriptName, StringComparison.Ordinal)
      && string.Equals(Normalize(declaredBase), basePath, StringComparison.Ordinal))
    {
      return true;
    }

    bool sawScript = false;
    bool sawBase = false;
    foreach (JsonProperty jsonProperty in element.EnumerateObject())
    {
      if (jsonProperty.Value.ValueKind != JsonValueKind.String)
      {
        continue;
      }

      string value = Normalize(jsonProperty.Value.GetString() ?? "");
      if (value.EndsWith(scriptName, StringComparison.Ordinal) && value.StartsWith(basePath + "/", StringComparison.Ordinal))
      {
        return true;
      }

      if (value.EndsWith(scriptName, StringComparison.Ordinal))
      {
        sawScript = true;
      }

      if (string.Equals(value, basePath, StringComparison.Ordinal))
      {
        sawBase = true;
      }
    }

    return sawScript && sawBase;
  }

  private static string? ReadString(JsonElement element, string name)
  {
    if (!element.TryGetProperty(name, out JsonElement property) || property.ValueKind != JsonValueKind.String)
    {
      return null;
    }

    return property.GetString();
  }

  private static bool XmlHasPair(XDocument documentXDocument, string scriptName, string basePath)
  {
    foreach (XElement elementXElement in documentXDocument.Descendants())
    {
      string? relativePath = ChildOrAttribute(elementXElement, "RelativePath");
      string? declaredBase = ChildOrAttribute(elementXElement, "BasePath");
      if (relativePath is null || declaredBase is null)
      {
        continue;
      }

      if (Normalize(relativePath).EndsWith(scriptName, StringComparison.Ordinal)
        && string.Equals(Normalize(declaredBase), basePath, StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static string? ChildOrAttribute(XElement elementXElement, string localName)
  {
    string? attribute = elementXElement.Attributes().FirstOrDefault(candidateXAttribute => candidateXAttribute.Name.LocalName == localName)?.Value;
    if (!string.IsNullOrWhiteSpace(attribute))
    {
      return attribute;
    }

    return elementXElement.Elements().FirstOrDefault(candidateXElement => candidateXElement.Name.LocalName == localName)?.Value;
  }

  private static IEnumerable<string> ReadBasePaths(ZipArchive zipArchive)
  {
    foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      string name = Normalize(zipArchiveEntry.FullName);
      if (name.EndsWith(".props", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".targets", StringComparison.OrdinalIgnoreCase))
      {
        using Stream stream = zipArchiveEntry.Open();
        XDocument documentXDocument = XDocument.Load(stream);
        foreach (XElement elementXElement in documentXDocument.Descendants())
        {
          string? declaredBase = ChildOrAttribute(elementXElement, "BasePath");
          if (!string.IsNullOrWhiteSpace(declaredBase))
          {
            yield return Normalize(declaredBase);
          }
        }
      }
    }
  }

  private static string ReadPackageId(ZipArchive zipArchive)
  {
    ZipArchiveEntry? zipArchiveEntry = zipArchive.Entries.FirstOrDefault(zipArchiveEntry =>
      zipArchiveEntry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
    zipArchiveEntry.ShouldNotBeNull();
    using Stream stream = zipArchiveEntry.Open();
    XDocument documentXDocument = XDocument.Load(stream);
    string? packageId = documentXDocument.Descendants().FirstOrDefault(xElement => xElement.Name.LocalName == "id")?.Value.Trim();
    packageId.ShouldNotBeNullOrWhiteSpace();
    return packageId;
  }

  private static string FindRepoRoot()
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

    throw new InvalidOperationException("Could not find timewarp-state.slnx walking up from the test assembly.");
  }

  private static string Normalize(string path) => path.Replace('\\', '/');
}
