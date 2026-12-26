#region Purpose
// Registers the DevTools span exporter when the AppHost published an endpoint.
#endregion

#region Design
// No-op when TIMEWARP_STATE_DEVTOOLS_ENDPOINT is unset, so a production host that references this
// package by accident does not open a socket. A value that is set but not an absolute URI throws
// InvalidOperationException: only the AppHost sets it, so a bad value is a wiring error to fail
// fast. The batch delay is short so the inspector stays close to the click. Protocol is the dev-only JSON document, not OTLP.

// Set this environment variable to the DevTools origin,
// for example http://localhost:5288. The exporter posts to /ingest/spans under it.
// Adds a batch processor that copies TimeWarp.State activities to DevTools.
// Does nothing when EndpointEnvironmentVariable is unset or blank.
// The tracer provider builder.
// The same builder.
// builder is null.
// EndpointEnvironmentVariable is set but is not an absolute URI.
// Posts the State manifest of each assembly in assemblies to DevTools in the background at startup.
// Does nothing when EndpointEnvironmentVariable is unset or blank, or when its value is not an absolute
// URI (no error is raised). A down inspector never fails the app. Startup retries are bounded.
// The service collection.
// Assemblies compiled with the State source generator. One without states contributes nothing.
// The same collection.
// serviceProvider or assemblies is null.
// A factory, not an instance, so the container owns the publisher and disposes it and its HttpClient.
#endregion

namespace TimeWarp.State.DevTools.Export;

public static class TimeWarpStateDevToolsExport
{
  public const string EndpointEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";

  public static TracerProviderBuilder AddTimeWarpStateDevToolsExporter(this TracerProviderBuilder tracerProviderBuilder)
  {
    ArgumentNullException.ThrowIfNull(tracerProviderBuilder);

    string? endpoint = Environment.GetEnvironmentVariable(EndpointEnvironmentVariable);
    if (string.IsNullOrWhiteSpace(endpoint))
    {
      return tracerProviderBuilder;
    }

    if (!Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out Uri? baseUri))
    {
      throw new InvalidOperationException
      (
        $"{EndpointEnvironmentVariable} must be an absolute URI. Value: '{endpoint}'."
      );
    }

    Uri ingestUri = IngestUri(baseUri);
    return tracerProviderBuilder.AddProcessor
    (
      serviceProvider => new BatchActivityExportProcessor
      (
        new DevToolsSpanExporter(ingestUri, serviceProvider.GetService<ILogger<DevToolsSpanExporter>>()),
        scheduledDelayMilliseconds: 200
      )
    );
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

  public static Uri ManifestIngestUri(Uri baseUri)
  {
    ArgumentNullException.ThrowIfNull(baseUri);
    string text = baseUri.AbsoluteUri;
    if (!text.EndsWith('/'))
    {
      text += "/";
    }

    return new Uri(new Uri(text, UriKind.Absolute), "ingest/manifest");
  }

  public static IServiceCollection AddTimeWarpStateDevToolsManifest(this IServiceCollection serviceCollection, params Assembly[] assemblies)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(assemblies);

    string? endpoint = Environment.GetEnvironmentVariable(EndpointEnvironmentVariable);
    if (string.IsNullOrWhiteSpace(endpoint) || !Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out Uri? baseUri))
    {
      return serviceCollection;
    }

    Uri ingestUri = ManifestIngestUri(baseUri);
    Assembly[] manifestAssemblies = [.. assemblies];
    serviceCollection.AddSingleton<IHostedService>(serviceProvider =>
      new DevToolsManifestPublisher(ingestUri, manifestAssemblies, serviceProvider.GetService<ILogger<DevToolsManifestPublisher>>()));
    return serviceCollection;
  }
}
