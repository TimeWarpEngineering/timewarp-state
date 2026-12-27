#region Purpose
// Opens every nupkg from dev pack and fails on missing required entries or forbidden entries.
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
// TimeWarp.State.Plus must pair both document-title.js and download-file.js with
// _content/TimeWarp.State.Plus. Either script alone is a failure.
// JSON pairing reads static web asset manifests only: build/, buildTransitive/, and
// names ending in .PackageAssets.json. contentFiles tsconfig is JSONC and is not parsed.
// The embedded portable PDB is compressed, so its document names need a separate check.
// Analyzer and source-generator assemblies are packed inside TimeWarp.State under analyzers/dotnet/cs.
// The Blazor module is fingerprinted in the nupkg (a hash sits before .lib.module.js), so the
// assertion is that suffix plus BasePath _content/TimeWarp.State on the same asset object.
#endregion

namespace TimeWarp.State.Packaging.Tests;

public class NupkgContent_Should_
{
  private const string BlazorModuleScript = ".lib.module.js";
  private const string BlazorContentBase = "_content/TimeWarp.State";
  private const string PlusContentBase = "_content/TimeWarp.State.Plus";
  private const string PlusDocumentTitleScript = "document-title.js";
  private const string PlusDownloadFileScript = "download-file.js";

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
        AssertEmbeddedSymbols(dllZipArchiveEntry, repoRoot);
      }
    }
  }

  public static void IgnoreACommentInContentFilesTsconfig()
  {
    using ZipArchive zipArchive = Archive(
      ("contentFiles/any/net11.0/tsconfig.json", """{ /* comment */ "compilerOptions": {} }"""));

    HasAssetPair(zipArchive, PlusDocumentTitleScript, PlusContentBase).ShouldBeFalse();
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

    HasAssetPair(zipArchive, PlusDocumentTitleScript, PlusContentBase).ShouldBeTrue();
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
    switch (packageId)
    {
      case "TimeWarp.State":
        entries.ShouldContain("analyzers/dotnet/cs/timewarp-state-analyzer.dll");
        entries.ShouldContain("analyzers/dotnet/cs/timewarp-state-analyzer-code-fixes.dll");
        entries.ShouldContain("analyzers/dotnet/cs/timewarp-state-source-generator.dll");
        entries.ShouldContain("lib/net11.0/TimeWarp.State.dll");
        break;

      case "TimeWarp.State.Blazor":
        entries.ShouldNotContain(path => path.StartsWith("contentFiles/", StringComparison.OrdinalIgnoreCase));
        entries.ShouldNotContain(path => path.EndsWith(".ts", StringComparison.OrdinalIgnoreCase));
        AssertBlazorSourceMaps(zipArchive);
        AssertStaticWebAsset(packageId, zipArchive, entries, BlazorModuleScript, BlazorContentBase);
        entries.ShouldContain("lib/net11.0/TimeWarp.State.Blazor.dll");
        break;

      case "TimeWarp.State.Plus":
        AssertStaticWebAsset(packageId, zipArchive, entries, PlusDocumentTitleScript, PlusContentBase);
        AssertStaticWebAsset(packageId, zipArchive, entries, PlusDownloadFileScript, PlusContentBase);
        entries.ShouldContain("lib/net11.0/timewarp-state-plus.dll");
        break;

      case "TimeWarp.State.Policies":
      case "TimeWarp.State.Telemetry":
      case "TimeWarp.State.DevTools.Export":
      case "TimeWarp.State.DevTools.Wasm":
        entries.ShouldContain($"lib/net11.0/{packageId}.dll");
        break;

      default:
        throw new InvalidOperationException($"no expected layout for {packageId}");
    }
  }

  private static void AssertEmbeddedSymbols(ZipArchiveEntry dllZipArchiveEntry, string repoRoot)
  {
    using Stream stream = dllZipArchiveEntry.Open();
    using MemoryStream memoryStream = new();
    stream.CopyTo(memoryStream);
    ReadOnlySpan<byte> bytes = memoryStream.GetBuffer().AsSpan(0, (int)memoryStream.Length);
    foreach (string path in new[] { repoRoot, Normalize(repoRoot) }.Distinct(StringComparer.Ordinal))
    {
      bytes.IndexOf(Encoding.UTF8.GetBytes(path)).ShouldBe(-1, dllZipArchiveEntry.FullName);
      bytes.IndexOf(Encoding.Unicode.GetBytes(path)).ShouldBe(-1, dllZipArchiveEntry.FullName);
    }

    memoryStream.Position = 0;
    using PEReader peReader = new(memoryStream);
    DebugDirectoryEntry debugDirectoryEntry = peReader.ReadDebugDirectory()
      .SingleOrDefault(candidateDebugDirectoryEntry => candidateDebugDirectoryEntry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);
    debugDirectoryEntry.Type.ShouldBe(DebugDirectoryEntryType.EmbeddedPortablePdb, dllZipArchiveEntry.FullName);
    using MetadataReaderProvider metadataReaderProvider = peReader.ReadEmbeddedPortablePdbDebugDirectoryData(debugDirectoryEntry);
    MetadataReader metadataReader = metadataReaderProvider.GetMetadataReader();
    metadataReader.Documents.Count.ShouldBeGreaterThan(0, dllZipArchiveEntry.FullName);
    foreach (DocumentHandle documentHandle in metadataReader.Documents)
    {
      string name = metadataReader.GetString(metadataReader.GetDocument(documentHandle).Name);
      Normalize(name).ShouldNotContain(Normalize(repoRoot), customMessage: dllZipArchiveEntry.FullName);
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
