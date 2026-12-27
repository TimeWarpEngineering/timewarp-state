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

    foreach (string suite in suites)
    {
      await RunStep($"Run {suite}", () => DotNet.Tool()
        .Run("fixie")
        .WithArguments(suite, "--configuration", "Release", "--no-build")
        .RunAsync());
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
