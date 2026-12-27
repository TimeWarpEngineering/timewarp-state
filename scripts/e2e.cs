#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package TimeWarp.Nuru
#:property EnablePreviewFeatures=true
#:include e2e-build.cs
#:include e2e-sut-host.cs
#:include e2e-tests.cs
#:include e2e-dev-certs.cs

#region Purpose
// Runfile behind dev e2e: publishes the test app, starts it, and runs the Playwright end-to-end tests.
#endregion

#region Design
// Run is orchestration only. It sets NUGET_PACKAGES to artifacts/nuget-packages, then restores tools and cleans,
// trusts dev certs only over https, builds the analyzer and source generator, publishes the server
// to tests/test-app/output, builds the tests, and ensures Chromium is installed.
// It then starts the SUT on a free loopback port through SutHost, waits up to 30 seconds, runs dotnet test with
// chrome.runsettings and XPlat Code Coverage into artifacts/coverage, and stops the SUT. A failed required step (E2eStepFailedException) or a failed test run sets
// Environment.ExitCode to 1. The handler returns normally, so ScriptContext disposes; Environment.Exit is never called.
// --skip-setup skips tool restore, dev certs, and the browser step for a box that is already set up; clean and the
// builds still run. --with-deps asks for Playwright's system packages outside CI (CI always asks; see e2e-build.cs).

// workflow.yml sets UseHttp; default to http when the variable is unset or unparseable.
// DisposeAsync never throws, and the logs are read only after the writers are closed.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .Map("--skip-setup --with-deps")
    .WithHandler(App.Run)
    .AsCommand()
    .Done()
  .Build();

return await nuruApp.RunAsync(args);

static partial class App
{
  const string SutProjectPath = "./tests/test-app/test-app-server/test-app-server.csproj";
  const string SampleProjectPath = "./samples/06-render-control/wasm/sample-06-wasm/sample-06-wasm.csproj";
  const string OutputPath = "./tests/test-app/output";
  const string TestProjectDir = "./tests/test-app-end-to-end-tests";
  const string TestProjectPath = TestProjectDir + "/test-app-end-to-end-tests.csproj";
  const string AnalyzerProjectPath = "./source/timewarp-state-analyzer/timewarp-state-analyzer.csproj";
  const string SourceGeneratorProjectPath = "./source/timewarp-state-source-generator/timewarp-state-source-generator.csproj";
  static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(30);

  public static async Task Run(bool skipSetup, bool withDeps)
  {
    using ScriptContext scriptContext = ScriptContext.FromRelativePath("..");
    DevCli.NuGetPackageIsolation.Isolation isolation =
      DevCli.NuGetPackageIsolation.Apply(Directory.GetCurrentDirectory());
    WriteLine($"NUGET_PACKAGES={isolation.IsolatedPackagesFolder}");

    bool useHttp = !bool.TryParse(Environment.GetEnvironmentVariable("UseHttp"), out bool parsedUseHttp) || parsedUseHttp;

    try
    {
      if (skipSetup)
      {
        WriteLine("--skip-setup: skipping tool restore, dev certs, and browser install.");
      }

      await RunStep("Restore-Tools-And-Cleanup", () => RestoreToolsAndCleanup(OutputPath, restoreTools: !skipSetup));
      await RunStep("Install-LinuxDevCerts", async () =>
      {
        if (skipSetup)
        {
          WriteLine("Skipping dev-certs: --skip-setup.");
          return;
        }

        if (useHttp)
        {
          WriteLine("Skipping dev-certs trust: E2E runs over http (UseHttp=true).");
          return;
        }

        await InstallLinuxDevCerts();
      });
      await RunStep("Build-Analyzer", () => BuildReleaseProject(AnalyzerProjectPath));
      await RunStep("Build-SourceGenerator", () => BuildReleaseProject(SourceGeneratorProjectPath));
      await RunStep("Build-And-Publish-Sut", () => BuildAndPublishSut(SutProjectPath, OutputPath));
      await RunStep("Build-Render-Control", () => BuildReleaseProject(SampleProjectPath));
      await RunStep("Build-Test", () => BuildTest(TestProjectPath));
      await RunStep("Ensure-Browsers-Installed", async () =>
      {
        if (skipSetup)
        {
          WriteLine("Skipping browser install: --skip-setup.");
          return;
        }

        await EnsureBrowsersInstalled(TestProjectPath, withDeps);
      });

      string coverageDirectory = Path.GetFullPath(Path.Combine("artifacts", "coverage"));
      if (!await RunTestsAgainstSut(useHttp, coverageDirectory))
      {
        WriteLine("E2E tests failed.");
        Environment.ExitCode = 1;
      }
    }
    catch (E2eStepFailedException e2eStepFailedException)
    {
      WriteLine($"E2E run failed: {e2eStepFailedException.Message}");
      Environment.ExitCode = 1;
    }
  }

  static int GetFreePort()
  {
    using System.Net.Sockets.TcpListener tcpListener = new(System.Net.IPAddress.Loopback, 0);
    tcpListener.Start();
    return ((System.Net.IPEndPoint)tcpListener.LocalEndpoint).Port;
  }

  static async Task<bool> RunTestsAgainstSut(bool useHttp, string coverageDirectory)
  {
    WriteStepHeader("Start-Sut");
    int sutPort = GetFreePort();
    string sutUrl = $"{(useHttp ? "http" : "https")}://localhost:{sutPort}";
    SutHost sutHost = SutHost.Start(OutputPath, sutUrl);
    WriteStepFooter("Start-Sut");

    SutHost? sampleSutHost = null;
    bool testsPassed = false;
    try
    {
      await RunStep("Wait-For-Sut", () => sutHost.WaitUntilReadyAsync(ReadyTimeout));

      string sampleUrl = $"http://localhost:{GetFreePort()}";
      sampleSutHost = SutHost.StartSample(OutputPath, SampleProjectPath, sampleUrl);
      await RunStep("Wait-For-Render-Control", () => sampleSutHost.WaitUntilReadyAsync(ReadyTimeout));

      WriteStepHeader("Run-Tests");
      bool successful = await RunTests(TestProjectDir, useHttp, sutPort, sampleUrl, coverageDirectory);
      sampleSutHost.ThrowIfExited();
      sutHost.ThrowIfExited();
      testsPassed = successful;
      WriteStepFooter("Run-Tests");
    }
    finally
    {
      if (sampleSutHost is not null)
      {
        await sampleSutHost.DisposeAsync();
        if (!testsPassed) await sampleSutHost.DisplayLogsAsync();
      }
      await sutHost.DisposeAsync();
      if (testsPassed)
      {
        WriteLine("Tests passed. SUT logs available at:");
        WriteLine($"Output log: {sutHost.OutputLogPath}");
        WriteLine($"Error log: {sutHost.ErrorLogPath}");
      }
      else
      {
        await sutHost.DisplayLogsAsync();
      }
    }

    return testsPassed;
  }

  static async Task RunStep(string stepName, Func<Task> step)
  {
    WriteStepHeader(stepName);
    await step();
    WriteStepFooter(stepName);
  }

  static void WriteStepHeader(string stepName) => WriteLine($"\n========== Starting: {stepName} ==========");

  static void WriteStepFooter(string stepName) => WriteLine($"========== Completed: {stepName} ==========\n");
}
