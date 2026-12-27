#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package TimeWarp.Nuru
#:property EnablePreviewFeatures=true

#region Purpose
// Runfile that runs the test app server locally over http.
#endregion

#region Design
// Sets ASPNETCORE_ENVIRONMENT=Development and UseHttp=true, builds the analyzer and source generator
// first because the test app does not reference them directly, then dotnet run with the http launch profile.

// Set environment variables like the original PowerShell script
// The analyzer is not directly referenced by the test app, so we need to build it first
// Run the test app server with launch profile http
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .Map("")
    .WithHandler(App.RunTestApp)
    .AsCommand()
    .Done()
  .Build();

return await nuruApp.RunAsync(args);

static class App
{
  public static async Task RunTestApp()
  {
    using var scriptContext = ScriptContext.FromRelativePath("..");

    Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
    Environment.SetEnvironmentVariable("UseHttp", "true");

    var exitCode = await DotNet.Build()
        .WithProject("./source/timewarp-state-analyzer/timewarp-state-analyzer.csproj")
        .RunAsync();
    if (exitCode != 0) Environment.Exit(1);

    exitCode = await DotNet.Build()
        .WithProject("./source/timewarp-state-source-generator/timewarp-state-source-generator.csproj")
        .RunAsync();
    if (exitCode != 0) Environment.Exit(1);

    exitCode = await DotNet.Run()
        .WithTarget(RunTarget.Project("./tests/test-app/test-app-server/test-app-server.csproj"))
        .WithLaunchProfile("http")
        .RunAsync();

    if (exitCode != 0)
    {
        Environment.Exit(1);
    }
  }
}
