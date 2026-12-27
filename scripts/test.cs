#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package TimeWarp.Nuru
#:property EnablePreviewFeatures=true

#region Purpose
// Run the Fixie unit suites against the Release build prepared by dev test or CI.
#endregion

#region Design
// Discover projects in the solution that was built. Pack runs the packaging
// suite separately once the nupkg files exist.
// Fixie launches a child process, so CI collects across the process tree.
// Check for product hits across the run since a suite may only inspect metadata.
#endregion

using System.Xml.Linq;

NuruApp nuruApp = NuruApp.CreateBuilder()
  .Map("")
    .WithHandler(App.RunTests)
    .AsCommand()
    .Done()
  .Build();

return await nuruApp.RunAsync(args);

static class App
{
  public static async Task RunTests()
  {
    using var scriptContext = ScriptContext.FromRelativePath("..");
    DevCli.NuGetPackageIsolation.Isolation isolation =
      DevCli.NuGetPackageIsolation.Apply(Directory.GetCurrentDirectory());
    WriteLine($"NUGET_PACKAGES={isolation.IsolatedPackagesFolder}");

    await RunStep("Restore local tools", () => DotNet.Tool()
      .Restore()
      .RunAsync());

    string[] suites = XDocument.Load("timewarp-state.slnx").Descendants("Project")
      .Select(projectXElement => projectXElement.Attribute("Path")!.Value.Replace('\\', '/'))
      .Where(path => path.StartsWith("tests/", StringComparison.Ordinal))
      .Where(path => !path.EndsWith("/timewarp-state-packaging-tests.csproj", StringComparison.Ordinal))
      .Where(path => XDocument.Load(path).Descendants("PackageReference")
        .Any(referenceXElement => (string?)referenceXElement.Attribute("Include") == "TimeWarp.Fixie"))
      .Select(path => Path.GetFileNameWithoutExtension(path))
      .Order(StringComparer.Ordinal)
      .ToArray();

    if (suites.Length == 0)
    {
      throw new InvalidOperationException("No Fixie unit suites found in timewarp-state.slnx.");
    }

    bool collectCoverage = Environment.GetEnvironmentVariable("COLLECT_UNIT_COVERAGE") == "true";
    const string coverageDirectory = "artifacts/coverage";
    if (collectCoverage)
    {
      Directory.CreateDirectory(coverageDirectory);
    }

    bool coveredProduct = false;
    foreach (string suite in suites)
    {
      string[] arguments = [suite, "--configuration", "Release", "--no-build"];
      if (!collectCoverage)
      {
        await RunStep($"Run {suite}", () => DotNet.Tool()
          .Run("fixie")
          .WithArguments(arguments)
          .RunAsync());
        continue;
      }

      string report = Path.Combine(coverageDirectory, $"{suite}.cobertura.xml");
      File.Delete(report);
      await RunStep($"Collect coverage for {suite}", () => DotNet.Tool()
        .Run("dotnet-coverage")
        .WithArguments(["collect", "--settings", "scripts/coverage.xml", "--output-format", "cobertura",
          "--output", report, "dotnet", "tool", "run", "fixie", "--", .. arguments])
        .RunAsync());
      coveredProduct |= (long?)XDocument.Load(report).Root?.Attribute("lines-covered") > 0;
    }

    if (collectCoverage && !coveredProduct)
    {
      throw new InvalidOperationException("The unit suites covered no product lines.");
    }
  }

  static async Task RunStep(string name, Func<Task<int>> step)
  {
    WriteLine($"==> {name}");

    int exitCode;
    try
    {
      exitCode = await step();
    }
    catch (Exception exception)
    {
      await Error.WriteLineAsync($"{name} failed: {exception.Message.Split('\n')[0]}");
      Environment.Exit(1);
      return;
    }

    if (exitCode != 0)
    {
      await Error.WriteLineAsync($"{name} failed: exit code {exitCode}");
      Environment.Exit(1);
    }
  }
}
