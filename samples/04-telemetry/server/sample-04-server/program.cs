#region Purpose
// Entry point for the telemetry sample: a Blazor Server app that emits TimeWarp.State action spans.
#endregion

#region Design
// Adds AddTimeWarpStateBlazor(), AddTimeWarpStateTelemetry() and OpenTelemetry tracing for the TimeWarp.State ActivitySource.
// Framework HTTP, Blazor, circuit, and SignalR spans come from the .NET 11 sources in NativeTraceSources. The sample
// subscribes with AddSource and does not reference OpenTelemetry.Instrumentation.AspNetCore. The OTLP exporter is added
// only when OTEL_EXPORTER_OTLP_ENDPOINT is set.
// AddTimeWarpStateDevToolsExporter copies the same activities to DevTools when
// TIMEWARP_STATE_DEVTOOLS_ENDPOINT is set, and turns snapshots on for that run.
// Load the static web assets manifest outside Development so the browser can fetch
// _framework/blazor.web.js and the separate WebAssembly counter project's assets.
// In Development the host maps
// GET /_timewarp/state-devtools so the browser can learn the inspector origin.
#endregion

namespace Sample04Server;

public class Program
{
  public static void Main(string[] args)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);

    webApplicationBuilder.Services.AddRazorComponents()
      .AddInteractiveServerComponents()
      .AddInteractiveWebAssemblyComponents();

    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
    webApplicationBuilder.Services.AddTimeWarpState();
    webApplicationBuilder.Services.AddTimeWarpStateBlazor();

    string? devToolsEndpoint = Environment.GetEnvironmentVariable
    (
      TimeWarpStateDevToolsExport.EndpointEnvironmentVariable
    );
    webApplicationBuilder.Services.AddTimeWarpStateTelemetry
    (
      timeWarpStateTelemetryOptions =>
      {
        if (string.IsNullOrWhiteSpace(devToolsEndpoint))
        {
          return;
        }

        timeWarpStateTelemetryOptions.IncludeSnapshots = true;
        timeWarpStateTelemetryOptions.JsonSerializerOptions = SampleJsonContext.Default.Options;
      }
    );

    webApplicationBuilder.Services.AddOpenTelemetry()
      .WithTracing
      (
        tracerProviderBuilder =>
        {
          tracerProviderBuilder.AddSource(TimeWarpStateTelemetry.ActivitySourceName);
          tracerProviderBuilder.AddSource(NativeTraceSources.AspNetCore);
          tracerProviderBuilder.AddSource(NativeTraceSources.Components);
          tracerProviderBuilder.AddSource(NativeTraceSources.Circuits);
          tracerProviderBuilder.AddSource(NativeTraceSources.SignalRServer);
          if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")))
          {
            tracerProviderBuilder.AddOtlpExporter();
          }

          tracerProviderBuilder.AddTimeWarpStateDevToolsExporter();
        }
      );

    WebApplication webApplication = webApplicationBuilder.Build();

    if (!webApplication.Environment.IsDevelopment())
    {
      webApplication.UseExceptionHandler("/Error");
      webApplication.UseHsts();
    }

    webApplication.UseHttpsRedirection();
    StaticWebAssetsLoader.UseStaticWebAssets(webApplication.Environment, webApplication.Configuration);
    webApplication.MapStaticAssets();
    webApplication.UseAntiforgery();

    webApplication.MapRazorComponents<App>()
      .AddInteractiveServerRenderMode()
      .AddInteractiveWebAssemblyRenderMode()
      .AddAdditionalAssemblies(typeof(Sample04Wasm.Program).Assembly);

    webApplication.MapTimeWarpStateDevToolsClientConfig();

    webApplication.Run();
  }
}
