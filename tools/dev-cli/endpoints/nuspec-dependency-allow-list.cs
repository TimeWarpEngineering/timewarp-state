#region Purpose
// Allow-list of NuGet dependency ids that packed TimeWarp.State packages may declare.
#endregion

#region Design
// Direct nuspec dependencies are the consumer restore graph. Roslyn and JetBrains.Annotations are
// compile-time only and must not appear. A package id with no entry fails closed. The check compares
// ids only, so a version bump of an allowed dependency stays green. dev pack reads each nupkg; the
// unit tests feed the same check a nuspec that adds a dependency outside the list, and check each
// packable project's public PackageReference ids against its entry so a new reference fails before pack.
#endregion

namespace DevCli;

internal static class NuspecDependencyAllowList
{
  internal static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedByPackageId =
    new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
    {
      ["TimeWarp.State"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "TimeWarp.Mediator",
      },
      ["TimeWarp.State.Blazor"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "Microsoft.AspNetCore.Components.Web",
        "TimeWarp.State",
      },
      ["TimeWarp.State.Plus"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "Blazored.LocalStorage",
        "Blazored.SessionStorage",
        "Microsoft.AspNetCore.Components.Web",
        "TimeWarp.State",
        "TimeWarp.State.Blazor",
      },
      ["TimeWarp.State.Telemetry"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "TimeWarp.Mediator",
        "TimeWarp.State",
      },
      ["TimeWarp.State.Policies"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "NetArchTest.eNhancedEdition",
        "Shouldly",
        "TimeWarp.State",
      },
      ["TimeWarp.State.DevTools.App"] = new HashSet<string>(StringComparer.Ordinal),
      ["TimeWarp.State.DevTools.Export"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "OpenTelemetry",
        "TimeWarp.State",
      },
      ["TimeWarp.State.DevTools.Hosting"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "Aspire.Hosting",
        "Aspire.Hosting.Dotnet",
        "TimeWarp.State.DevTools.App",
        "YamlDotNet",
      },
      ["TimeWarp.State.DevTools.Wasm"] = new HashSet<string>(StringComparer.Ordinal)
      {
        "Microsoft.AspNetCore.Components.WebAssembly",
      },
    };

  internal static IReadOnlyList<string> ReadDependencyIds(string nuspecXml) =>
    ReadDependencyIds(System.Xml.Linq.XDocument.Parse(nuspecXml));

  internal static IReadOnlyList<string> ReadDependencyIds(System.Xml.Linq.XDocument documentXDocument)
  {
    return documentXDocument
      .Descendants()
      .Where(xElement => xElement.Name.LocalName == "dependency")
      .Select(xElement => (string?)xElement.Attribute("id"))
      .Where(id => !string.IsNullOrWhiteSpace(id))
      .Select(id => id!)
      .Distinct(StringComparer.Ordinal)
      .OrderBy(id => id, StringComparer.Ordinal)
      .ToArray();
  }

  internal static IReadOnlyList<string> FindDisallowed(string packageId, IEnumerable<string> dependencyIds)
  {
    if (!AllowedByPackageId.TryGetValue(packageId, out IReadOnlySet<string>? readOnlySet))
    {
      return [$"<no allow-list for {packageId}>"];
    }

    return dependencyIds
      .Where(id => !readOnlySet.Contains(id))
      .Distinct(StringComparer.Ordinal)
      .OrderBy(id => id, StringComparer.Ordinal)
      .ToArray();
  }

  internal static IReadOnlyList<string> ReadDependencyIdsFromNupkg(string nupkgPath)
  {
    using System.IO.Compression.ZipArchive zipArchive = System.IO.Compression.ZipFile.OpenRead(nupkgPath);
    System.IO.Compression.ZipArchiveEntry? zipArchiveEntry = zipArchive.Entries.FirstOrDefault(zipArchiveEntry =>
      zipArchiveEntry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase)
      && !zipArchiveEntry.FullName.Contains('/', StringComparison.Ordinal));

    if (zipArchiveEntry is null)
    {
      throw new InvalidOperationException($"No nuspec in {nupkgPath}.");
    }

    using Stream stream = zipArchiveEntry.Open();
    System.Xml.Linq.XDocument documentXDocument = System.Xml.Linq.XDocument.Load(stream);
    return ReadDependencyIds(documentXDocument);
  }
}
