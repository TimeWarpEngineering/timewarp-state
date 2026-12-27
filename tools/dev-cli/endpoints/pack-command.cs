#region Purpose
// Pack the derived IsPackable project set into artifacts/packages
#endregion
#region Design
// Discovers packable projects via IPackableProjectService (MSBuild IsPackable).
// Sets NUGET_PACKAGES to artifacts/nuget-packages and refuses to pack when the shared
// global cache already holds that version from a local path. Clears artifacts/packages
// first so leftovers cannot ship. Reads <Version> from source/Directory.Build.props,
// verifies the nupkg set with CiRunPromotion, rejects any nuspec dependency id
// outside NuspecDependencyAllowList, then runs the nupkg content tests.
// Those tests are not part of dev test: the workflow tests before this command packs.

// source/Directory.Build.props sets GeneratePackageOnBuild=true. Under the .NET 11 SDK an
// explicit `dotnet pack` of such a project skips Build and silently omits the Razor class
// library's staticwebassets/ files (scoped CSS bundle, wwwroot JS) from the nupkg.
// Packing with GeneratePackageOnBuild=false makes Pack depend on Build so they are included.
#endregion

namespace DevCli.Commands;

[NuruRoute("pack", Description = "Pack packable projects into artifacts/packages")]
internal sealed class PackCommand : ICommand<Unit>
{
  internal bool ReleaseBuilt { get; init; }

  internal sealed class Handler : IRequestHandler<PackCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly IPackableProjectService PackableProjectService;

    public Handler(ITerminal terminal, IPackableProjectService packableProjectService)
    {
      Terminal = terminal;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(PackCommand command, CancellationToken ct)
    {
      string? repoRoot = Git.FindRoot();
      if (repoRoot is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      IReadOnlyList<PackableProject> packableProjects = await PackableProjectService
        .GetPackableProjectsAsync(repoRoot, ct)
        .ConfigureAwait(false);

      if (packableProjects.Count == 0)
      {
        Terminal.WriteErrorLine("Pack failed: no packable projects found under source/.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string? version = ReadPropsVersion(repoRoot);
      if (string.IsNullOrWhiteSpace(version))
      {
        Terminal.WriteErrorLine("Pack failed: could not read <Version> from source/Directory.Build.props.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      NuGetPackageIsolation.Isolation isolation = NuGetPackageIsolation.Apply(repoRoot);
      Terminal.WriteLine($"NUGET_PACKAGES={isolation.IsolatedPackagesFolder}");
      IReadOnlyList<NuGetPackageIsolation.PoisonedCacheEntry> poisoned =
        NuGetPackageIsolation.FindPoisonedEntries(
          NuGetPackageIsolation.SharedCacheFolders(isolation),
          version,
          packableProjects.Select(packableProject => packableProject.PackageId));
      if (NuGetPackageIsolation.ReportPoisonedEntries(poisoned, message => Terminal.WriteErrorLine(message)) != 0)
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
      if (Directory.Exists(artifactsDir))
      {
        Directory.Delete(artifactsDir, recursive: true);
      }

      Directory.CreateDirectory(artifactsDir);

      Terminal.WriteLine($"Packable set ({packableProjects.Count}): {string.Join(", ", packableProjects.Select(packableProject => packableProject.PackageId))}");
      Terminal.WriteLine($"Output: {artifactsDir}");

      foreach (PackableProject packableProject in packableProjects)
      {
        Terminal.WriteLine($"Packing {packableProject.PackageId} {version}...");
        int packExit = await DotNet.Pack(packableProject.ProjectPath)
          .WithConfiguration("Release")
          .WithOutput(artifactsDir)
          .WithProperty("GeneratePackageOnBuild", "false")
          .WithWorkingDirectory(repoRoot)
          .WithNoValidation()
          .RunAsync(ct);

        if (packExit != 0)
        {
          Terminal.WriteErrorLine($"dotnet pack failed for {packableProject.PackageId}.".Red());
          Environment.ExitCode = packExit;
          return Unit.Value;
        }
      }

      string[] actualNupkgPaths = Directory.GetFiles(artifactsDir, "*.nupkg");
      IReadOnlyList<string> actualFileNames = [.. actualNupkgPaths.Select(Path.GetFileName)!];
      PackageSetVerification packageSetVerification = CiRunPromotion.VerifyPackageSet(actualFileNames, packableProjects, version);

      if (!packageSetVerification.IsMatch)
      {
        if (packageSetVerification.Missing.Count > 0)
        {
          Terminal.WriteErrorLine($"Pack failed: missing package(s): {string.Join(", ", packageSetVerification.Missing)}.");
        }

        if (packageSetVerification.Unexpected.Count > 0)
        {
          Terminal.WriteErrorLine($"Pack failed: unexpected package(s): {string.Join(", ", packageSetVerification.Unexpected)}.");
        }

        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (!NuspecDependenciesAllowed(actualNupkgPaths, version))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (!await NupkgContentMatchesAsync(repoRoot, command.ReleaseBuilt, ct))
      {
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine("\nPacked set verified.".Green());
      foreach (string fileName in actualFileNames.OrderBy(name => name, StringComparer.Ordinal))
      {
        Terminal.WriteLine($"  {fileName}");
      }

      return Unit.Value;
    }

    private async Task<bool> NupkgContentMatchesAsync(string repoRoot, bool releaseBuilt, CancellationToken cancellationToken)
    {
      Terminal.WriteLine("Checking nupkg content...");
      int toolRestore = await DotNet.Tool()
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .Restore()
        .RunAsync(cancellationToken);
      if (toolRestore != 0)
      {
        Terminal.WriteErrorLine("dotnet tool restore failed before the nupkg content tests.".Red());
        return false;
      }

      if (!releaseBuilt)
      {
        string testProject = Path.Combine(
          repoRoot,
          "tests",
          "timewarp-state-packaging-tests",
          "timewarp-state-packaging-tests.csproj");
        int buildExit = await DotNet.Build(testProject)
          .WithConfiguration("Release")
          .WithWorkingDirectory(repoRoot)
          .WithNoValidation()
          .RunAsync(cancellationToken);
        if (buildExit != 0)
        {
          Terminal.WriteErrorLine("nupkg content test project failed to build.".Red());
          return false;
        }
      }

      int testExit = await DotNet.Tool()
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .Run("fixie")
        .WithArguments("timewarp-state-packaging-tests", "--configuration", "Release", "--no-build")
        .RunAsync(cancellationToken);
      if (testExit != 0)
      {
        Terminal.WriteErrorLine("nupkg content tests failed.".Red());
        return false;
      }

      return true;
    }

    private bool NuspecDependenciesAllowed(IEnumerable<string> nupkgPaths, string version)
    {
      bool allowed = true;
      foreach (string nupkgPath in nupkgPaths.OrderBy(path => path, StringComparer.Ordinal))
      {
        string fileName = Path.GetFileName(nupkgPath);
        string packageId = PackageIdFromNupkgFileName(fileName, version);
        IReadOnlyList<string> dependencyIds = NuspecDependencyAllowList.ReadDependencyIdsFromNupkg(nupkgPath);
        IReadOnlyList<string> disallowed = NuspecDependencyAllowList.FindDisallowed(packageId, dependencyIds);
        if (disallowed.Count > 0)
        {
          Terminal.WriteErrorLine(
            $"Pack failed: {packageId} nuspec dependency outside the allow-list: {string.Join(", ", disallowed)}.".Red());
          allowed = false;
          continue;
        }

        string listed = dependencyIds.Count == 0 ? "(none)" : string.Join(", ", dependencyIds);
        Terminal.WriteLine($"  {packageId} dependencies: {listed}");
      }

      return allowed;
    }

    private static string PackageIdFromNupkgFileName(string fileName, string version)
    {
      string suffix = $".{version}.nupkg";
      if (!fileName.EndsWith(suffix, StringComparison.Ordinal))
      {
        throw new InvalidOperationException($"Nupkg '{fileName}' does not end with '{suffix}'.");
      }

      return fileName[..^suffix.Length];
    }

    private static string? ReadPropsVersion(string repoRoot)
    {
      string propsPath = Path.Combine(repoRoot, "source", "Directory.Build.props");
      if (!File.Exists(propsPath))
      {
        return null;
      }

      XDocument documentXDocument = XDocument.Load(propsPath);
      string? value = documentXDocument.Descendants("Version").FirstOrDefault()?.Value.Trim();
      return string.IsNullOrWhiteSpace(value) ? null : value;
    }
  }
}
