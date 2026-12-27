#region Purpose
// Runs the Playwright end-to-end project from the e2e runfile.
#endregion

#region Design
// scripts/e2e.cs names this file with #:include. Amuru 3 returns the dotnet test exit code, so a failed run is a
// false return, not an exception. UseHttp and SutPort are set only on the dotnet test child; the test host inherits them.
// BROWSER is pinned to chromium on the child. The Playwright test adapter reads BROWSER before the runsettings
// BrowserName, and a desktop shell often sets it to a launcher command (omarchy-launch-browser), which fails every
// test in setup. chromium is the browser chrome.runsettings names and the one the browser step installs.
#endregion

static partial class App
{
  static async Task<bool> RunTests(string testProjectDir, bool useHttp, int sutPort, string sampleUrl)
  {
    const string projectFile = "./test-app-end-to-end-tests.csproj";
    const string settingsFile = "playwright-settings/chrome.runsettings";
    const string browserName = "chromium";
    string useHttpValue = useHttp ? "true" : "false";

    WriteLine(
      $"Executing: SutPort={sutPort} UseHttp={useHttpValue} BROWSER={browserName} dotnet test {projectFile} " +
      $"--settings {settingsFile} --no-build");
    int exitCode = await DotNet.Test()
      .WithProject(projectFile)
      .WithNoBuild()
      .WithSettings(settingsFile)
      .WithWorkingDirectory(testProjectDir)
      .WithEnvironmentVariable("UseHttp", useHttpValue)
      .WithEnvironmentVariable("SutPort", sutPort.ToString(System.Globalization.CultureInfo.InvariantCulture))
      .WithEnvironmentVariable("RenderControlUrl", sampleUrl)
      .WithEnvironmentVariable("BROWSER", browserName)
      .RunAsync();

    if (exitCode != 0)
    {
      WriteLine($"dotnet test exited with {exitCode}.");
    }

    return exitCode == 0;
  }
}
