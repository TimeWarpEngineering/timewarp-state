#region Purpose
// Development-only CORS for POST /ingest/spans and POST /ingest/manifest, limited to configured browser origins.
#endregion

#region Design
// The server exporter is same-process HTTP and does not send Origin, so it needs no CORS.
// A browser post is cross-origin. The policy is registered only in Development and only when at
// least one absolute http(s) origin is configured. No origin means no CORS middleware, so the
// inspector is not an open sink. Origins come from TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS (Aspire
// sets that from every inspected app) and from TimeWarp:State:DevTools:CorsOrigins. Invalid entries
// are skipped. UseCors() enables the middleware without a global policy. SpanIngestEndpoint and
// ManifestIngestEndpoint call RequireCors so only POST /ingest/spans and POST /ingest/manifest receive
// allow headers. When that response already carries Access-Control-Allow-Origin and the preflight asks
// for private-network access, the response allows it. Other routes, including the Blazor circuit, do not.

// Comma- or semicolon-separated browser origins. Must match
// TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable. A test asserts the match.
// Registers PolicyName when the host is Development and at least one origin is configured.
// The inspector host builder.
// True when the policy is registered.
// builder is null.
// Enables CORS middleware without a global policy, and answers a private-network preflight
// on SpanIngestEndpoint.Route and ManifestIngestEndpoint.Route after the
// policy has allowed the origin. Call only when Add returned true. Both ingest routes call
// RequireCors with PolicyName.
// The inspector application.
// app is null.
#endregion

namespace TimeWarp.State.DevTools;

public static class DevToolsIngestCors
{
  public const string PolicyName = "TimeWarpStateDevToolsIngest";

  public const string OriginsEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS";

  public const string OriginsConfigurationKey = "TimeWarp:State:DevTools:CorsOrigins";

  public static bool Add(WebApplicationBuilder webApplicationBuilder)
  {
    ArgumentNullException.ThrowIfNull(webApplicationBuilder);
    if (!webApplicationBuilder.Environment.IsDevelopment())
    {
      return false;
    }

    string[] origins = ParseOrigins
    (
      Environment.GetEnvironmentVariable(OriginsEnvironmentVariable),
      webApplicationBuilder.Configuration[OriginsConfigurationKey],
      webApplicationBuilder.Configuration.GetSection(OriginsConfigurationKey)
    );
    if (origins.Length == 0)
    {
      return false;
    }

    webApplicationBuilder.Services.AddCors(corsOptions =>
    {
      corsOptions.AddPolicy(PolicyName, corsPolicyBuilder =>
      {
        corsPolicyBuilder.WithOrigins(origins)
          .WithMethods(HttpMethods.Post)
          .WithHeaders(HeaderNames.ContentType)
          .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
      });
    });
    return true;
  }

  public static void Use(WebApplication webApplication)
  {
    ArgumentNullException.ThrowIfNull(webApplication);
    webApplication.Use(async (httpContext, requestDelegate) =>
    {
      if
      (
        httpContext.Request.Path.StartsWithSegments(SpanIngestEndpoint.Route)
        || httpContext.Request.Path.StartsWithSegments(ManifestIngestEndpoint.Route)
      )
      {
        httpContext.Response.OnStarting(() =>
        {
          if
          (
            httpContext.Request.Headers.ContainsKey("Access-Control-Request-Private-Network")
            && httpContext.Response.Headers.ContainsKey(HeaderNames.AccessControlAllowOrigin)
          )
          {
            httpContext.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
          }

          return Task.CompletedTask;
        });
      }

      await requestDelegate(httpContext);
    });
    webApplication.UseCors();
  }

  internal static string[] ParseOrigins
  (
    string? environmentValue,
    string? configurationValue,
    IConfigurationSection? configurationSection
  )
  {
    List<string> raw = [];
    AddRaw(raw, environmentValue);
    AddRaw(raw, configurationValue);
    if (configurationSection is not null)
    {
      foreach (IConfigurationSection childConfigurationSection in configurationSection.GetChildren())
      {
        AddRaw(raw, childConfigurationSection.Value);
      }
    }

    List<string> origins = [];
    foreach (string value in raw)
    {
      foreach (string part in value.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
      {
        if (!Uri.TryCreate(part, UriKind.Absolute, out Uri? uri))
        {
          continue;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
          && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
          continue;
        }

        string origin = uri.GetLeftPart(UriPartial.Authority);
        if (origin.Length == 0 || origins.Contains(origin, StringComparer.Ordinal))
        {
          continue;
        }

        origins.Add(origin);
      }
    }

    return origins.ToArray();
  }

  private static void AddRaw(List<string> raw, string? value)
  {
    if (!string.IsNullOrWhiteSpace(value))
    {
      raw.Add(value);
    }
  }
}
