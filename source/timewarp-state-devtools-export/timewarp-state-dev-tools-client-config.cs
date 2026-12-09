#region Purpose
// Development-only route a hosted Blazor app uses to tell the browser the inspector origin.
#endregion

#region Design
// TIMEWARP_STATE_DEVTOOLS_ENDPOINT is process environment. The browser never sees it. The server
// that hosts the WASM app maps GET /_timewarp/state-devtools only in Development and returns that
// origin. Outside Development the route is not mapped. An unset variable is 204, not an empty
// origin, so the client stays idle. The body is camelCase JSON, separate from the span ingest
// document. A bad or missing value does not throw: the client treats that as opt-out.
// MapTimeWarpStateDevToolsClientConfig maps Path for the WASM exporter only when webApplication runs in
// Development, does nothing in every other environment, and returns the same webApplication. A null
// webApplication throws ArgumentNullException.
#endregion

namespace TimeWarp.State.DevTools.Export;

public sealed class TimeWarpStateDevToolsClientConfig
{
  public string Endpoint { get; set; } = "";
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TimeWarpStateDevToolsClientConfig))]
public sealed partial class TimeWarpStateDevToolsClientConfigJsonContext : JsonSerializerContext;

public static class TimeWarpStateDevToolsClientConfigEndpoint
{
  public const string Path = "/_timewarp/state-devtools";

  public static WebApplication MapTimeWarpStateDevToolsClientConfig(this WebApplication webApplication)
  {
    ArgumentNullException.ThrowIfNull(webApplication);
    if (!webApplication.Environment.IsDevelopment())
    {
      return webApplication;
    }

    webApplication.MapGet(Path, () =>
    {
      string? endpoint = Environment.GetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
      if (string.IsNullOrWhiteSpace(endpoint))
      {
        return Results.NoContent();
      }

      TimeWarpStateDevToolsClientConfig timeWarpStateDevToolsClientConfig = new()
      {
        Endpoint = endpoint.Trim()
      };
      return Results.Json(timeWarpStateDevToolsClientConfig, TimeWarpStateDevToolsClientConfigJsonContext.Default.TimeWarpStateDevToolsClientConfig);
    });

    return webApplication;
  }
}
