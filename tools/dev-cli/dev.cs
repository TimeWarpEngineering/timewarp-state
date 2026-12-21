#!/usr/bin/env -S dotnet --

#region Purpose
// Entry point for the TimeWarp.State development CLI
#endregion
#region Design
// Thin Nuru wrapper. Shared endpoints (clean, self-install, check-version) come
// from TimeWarp.Nuru.DevCli. Local endpoints: build (source, tests, and
// project-referenced samples; sample 00 auto omitted), test, e2e, pack,
// verify-samples (packs, then restores sample 00 auto from the local feed),
// workflow (PR verifies samples, which packs; release promotes CI artifacts). Product under source/.
// Apply points NUGET_PACKAGES at artifacts/nuget-packages before any command runs
// so child dotnet restores do not fill ~/.nuget/packages. Root nuget.config does
// not list artifacts/packages.
// UseTelemetry gives every route (local and DevCli-provided) a TimeWarp.Nuru.Behavior
// command span and duration metric. Export only happens when OTEL_EXPORTER_OTLP_ENDPOINT
// is set (see telemetry.md). IncomingTraceContext restores a caller's TRACEPARENT so
// command spans nest under ganda or CI. The dev CLI owns no ActivitySource of its own.
#endregion

string? repoRoot = Git.FindRoot();
if (repoRoot is not null)
{
  NuGetPackageIsolation.Apply(repoRoot);
}

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("dev")
  .WithDescription("Development CLI for timewarp-state")
  .UseTelemetry(nuruTelemetryOptions => nuruTelemetryOptions.ServiceName = "timewarp-state-dev")
  .ConfigureServices(serviceCollection =>
  {
    serviceCollection.AddSingleton<IRepoCleanService, RepoCleanService>();
    serviceCollection.AddSingleton<NuGetVersionService>();
    serviceCollection.AddSingleton<IRepoConfigService, RepoConfigService>();
    serviceCollection.AddSingleton<IPackableProjectService, PackableProjectService>();
  })
  .DiscoverEndpoints()
  .Build();

using IDisposable? disposable = IncomingTraceContext.Restore();
return await nuruApp.RunAsync(args);
