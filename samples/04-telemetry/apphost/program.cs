#region Purpose
// Aspire AppHost that launches the telemetry sample so action spans appear in the dashboard.
#endregion

#region Design
// Aspire supplies the OTLP endpoint used by the server to export traces to the dashboard.
#endregion

IDistributedApplicationBuilder distributedApplicationBuilder = DistributedApplication.CreateBuilder(args);
distributedApplicationBuilder.AddDotnetProject("sample-04-server", "../server/sample-04-server/sample-04-server.csproj");
distributedApplicationBuilder.Build().Run();
