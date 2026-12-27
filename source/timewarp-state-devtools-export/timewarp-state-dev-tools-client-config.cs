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
// A loopback collector (localhost, 127.0.0.0/8, ::1) is reachable only from the app host. When the
// app origin the browser sees is not loopback, the route returns 204 instead of advertising it, so a
// remote visitor's browser never posts to its own loopback interface. The origin is read from the
// request scheme and host, which forwarded headers middleware rewrites behind a reverse proxy.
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
  public const string Path = DevToolsEndpoint.DiscoveryPath;

  public static WebApplication MapTimeWarpStateDevToolsClientConfig(this WebApplication webApplication)
  {
    ArgumentNullException.ThrowIfNull(webApplication);
    if (!webApplication.Environment.IsDevelopment())
    {
      return webApplication;
    }

    webApplication.MapGet(Path, (HttpContext httpContext) =>
    {
      string? endpoint = Environment.GetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
      if (DevToolsEndpoint.Parse(endpoint) is not Uri endpointUri)
      {
        return Results.NoContent();
      }

      if (endpointUri.IsLoopback && !IsLoopbackRequestOrigin(httpContext.Request))
      {
        return Results.NoContent();
      }

      TimeWarpStateDevToolsClientConfig timeWarpStateDevToolsClientConfig = new()
      {
        Endpoint = endpointUri.OriginalString
      };
      return Results.Json(timeWarpStateDevToolsClientConfig, TimeWarpStateDevToolsClientConfigJsonContext.Default.TimeWarpStateDevToolsClientConfig);
    });

    return webApplication;
  }

  private static bool IsLoopbackRequestOrigin(HttpRequest httpRequest)
  {
    if (!httpRequest.Host.HasValue)
    {
      return false;
    }

    return IsLoopback($"{httpRequest.Scheme}://{httpRequest.Host.Value}");
  }

  private static bool IsLoopback(string uriText) =>
    Uri.TryCreate(uriText, UriKind.Absolute, out Uri? uri) && uri.IsLoopback;
}
