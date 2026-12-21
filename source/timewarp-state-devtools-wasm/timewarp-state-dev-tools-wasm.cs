#region Purpose
// Registers the browser DevTools exporter when an inspector origin is available in Development.
#endregion

#region Design
// Opt-in is the call, and a missing origin is a no-op: no listener and no socket. Outside
// Development the call returns without reading configuration or calling the discovery route.
// Resolution order is configuration TimeWarp:State:DevTools:Endpoint, then
// TIMEWARP_STATE_DEVTOOLS_ENDPOINT (empty in the browser), then GET {base}/_timewarp/state-devtools.
// The base address is given a trailing slash before the relative path is applied, so a path base
// such as /app/ is kept. A rooted path would drop it. A value that is not an absolute http(s) URI
// is ignored. The server
// exporter throws on a bad URI because only the AppHost sets it. Here a bad value must not take
// the browser app down. The ingest URI is {origin}/ingest/spans, the same shape as the server exporter.
// A loopback origin (localhost, 127.0.0.0/8, ::1) resolves to null when the app's base address is an
// absolute non-loopback URI. The collector then is the visitor's own machine, and posting there makes
// Chromium prompt for local network access. This covers every source, including an older server that
// still advertises a loopback collector to a remote origin. A null base address skips the check.

// Configuration key for the DevTools origin. Same meaning as
// EndpointEnvironmentVariable when that variable is visible to the process.
// Same variable WithTimeWarpStateDevTools sets. The browser process does not receive it.
// A test asserts this text matches the server exporter's constant.
// In Development, resolves an origin and registers DevToolsWasmExporter.
// Does nothing when the host is not Development or no origin is available.
// The WebAssembly host builder.
// The task that finishes registration.
// builder is null.
// Registers DevToolsWasmExporter when endpoint is an absolute
// http(s) origin. A null, blank, or non-absolute value registers nothing.
// The service collection.
// DevTools origin, or null.
// The same service collection.
// services is null.
// Resolves a DevTools origin. Returns null when isDevelopment is false,
// when no source has an origin, when the value is not an absolute http(s) URI, or when the
// origin is loopback and baseAddress is not.
// Does not throw for a missing inspector or a bad value.
// True when the host environment is Development.
// Value of EndpointConfigurationKey, or null.
// Host base address used for discovery. Null skips discovery.
// Optional handler for the discovery request.
// Cancels discovery.
// GETs DiscoveryPath under baseAddress, keeping a path base.
// Returns the endpoint field, or null when the route is absent, empty, or fails.
// Absolute base address of the host.
// Optional handler. The caller keeps ownership.
// Cancels the GET.
#endregion

namespace TimeWarp.State.DevTools.Wasm;

public static class TimeWarpStateDevToolsWasm
{
  public const string EndpointConfigurationKey = "TimeWarp:State:DevTools:Endpoint";

  public const string EndpointEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";

  public const string DiscoveryPath = "/_timewarp/state-devtools";

  public static async Task AddTimeWarpStateDevToolsWasmExporterAsync(this WebAssemblyHostBuilder webAssemblyHostBuilder)
  {
    ArgumentNullException.ThrowIfNull(webAssemblyHostBuilder);
    string? endpoint = await ResolveEndpointAsync
    (
      webAssemblyHostBuilder.HostEnvironment.IsDevelopment(),
      webAssemblyHostBuilder.Configuration[EndpointConfigurationKey],
      webAssemblyHostBuilder.HostEnvironment.BaseAddress
    ).ConfigureAwait(false);
    webAssemblyHostBuilder.Services.AddTimeWarpStateDevToolsWasmExporter(endpoint);
  }

  public static IServiceCollection AddTimeWarpStateDevToolsWasmExporter
  (
    this IServiceCollection serviceCollection,
    string? endpoint
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    if (!TryCreateIngestUri(endpoint, out Uri? ingestUri))
    {
      return serviceCollection;
    }

    serviceCollection.AddSingleton(new DevToolsWasmExporter(ingestUri));
    return serviceCollection;
  }

  public static async Task<string?> ResolveEndpointAsync
  (
    bool isDevelopment,
    string? configuredEndpoint,
    string? baseAddress,
    HttpMessageHandler? httpMessageHandler = null,
    CancellationToken cancellationToken = default
  )
  {
    if (!isDevelopment)
    {
      return null;
    }

    if (string.IsNullOrWhiteSpace(configuredEndpoint))
    {
      configuredEndpoint = Environment.GetEnvironmentVariable(EndpointEnvironmentVariable);
    }

    if (string.IsNullOrWhiteSpace(configuredEndpoint) && !string.IsNullOrWhiteSpace(baseAddress))
    {
      configuredEndpoint = await DiscoverEndpointAsync(baseAddress, httpMessageHandler, cancellationToken)
        .ConfigureAwait(false);
    }

    if (!TryNormalizeOrigin(configuredEndpoint, out string? origin))
    {
      return null;
    }

    if (IsLoopbackCollectorOnRemoteOrigin(origin, baseAddress))
    {
      return null;
    }

    return origin;
  }

  public static async Task<string?> DiscoverEndpointAsync
  (
    string baseAddress,
    HttpMessageHandler? httpMessageHandler = null,
    CancellationToken cancellationToken = default
  )
  {
    if (DiscoveryUri(baseAddress) is not Uri uri)
    {
      return null;
    }

    try
    {
      using HttpClient httpClient = httpMessageHandler is null
        ? new HttpClient()
        : new HttpClient(httpMessageHandler, disposeHandler: false);
      httpClient.Timeout = TimeSpan.FromSeconds(2);
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(uri, cancellationToken)
        .ConfigureAwait(false);
      if (httpResponseMessage.StatusCode == System.Net.HttpStatusCode.NoContent || !httpResponseMessage.IsSuccessStatusCode)
      {
        return null;
      }

      string body = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
      using JsonDocument jsonDocument = JsonDocument.Parse(body);
      if
      (
        !jsonDocument.RootElement.TryGetProperty("endpoint", out JsonElement endpoint)
        || endpoint.ValueKind != JsonValueKind.String
      )
      {
        return null;
      }

      return endpoint.GetString();
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
      return null;
    }
  }

  public static Uri IngestUri(Uri baseUri)
  {
    ArgumentNullException.ThrowIfNull(baseUri);
    string text = baseUri.AbsoluteUri;
    if (!text.EndsWith('/'))
    {
      text += "/";
    }

    return new Uri(new Uri(text, UriKind.Absolute), "ingest/spans");
  }

  private static Uri? DiscoveryUri(string baseAddress)
  {
    if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out Uri? baseUri))
    {
      return null;
    }

    string rooted = baseUri.AbsoluteUri;
    if (!rooted.EndsWith('/'))
    {
      rooted += "/";
    }

    string relative = DiscoveryPath.TrimStart('/');
    return new Uri(new Uri(rooted, UriKind.Absolute), relative);
  }

  private static bool IsLoopbackCollectorOnRemoteOrigin(string origin, string? baseAddress)
  {
    if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out Uri? baseUri))
    {
      return false;
    }

    return new Uri(origin, UriKind.Absolute).IsLoopback && !baseUri.IsLoopback;
  }

  private static bool TryCreateIngestUri(string? endpoint, out Uri ingestUri)
  {
    if (!TryNormalizeOrigin(endpoint, out string? origin))
    {
      ingestUri = null!;
      return false;
    }

    ingestUri = IngestUri(new Uri(origin, UriKind.Absolute));
    return true;
  }

  private static bool TryNormalizeOrigin(string? endpoint, out string origin)
  {
    origin = "";
    if (string.IsNullOrWhiteSpace(endpoint))
    {
      return false;
    }

    if (!Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out Uri? uri))
    {
      return false;
    }

    if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
      && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    origin = uri.GetLeftPart(UriPartial.Authority);
    return origin.Length > 0;
  }
}
