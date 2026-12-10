#region Purpose
// Accepts POST /ingest/manifest and stores each valid State manifest in InspectorManifest.
#endregion

#region Design
// Mirrors SpanIngestEndpoint. The body is untrusted: JSON content type only, status 415, 1 MiB cap including chunked
// bodies, status 413, malformed JSON, a missing list, or a SchemaVersion that IngestSchema.IsAccepted refuses is
// status 400. A missing SchemaVersion reads as version 1, and unknown JSON fields are ignored. Each entry is manifest JSON text parsed with
// StateManifest.Parse; an entry that is null, too long, or not a manifest is skipped, not an error, so one bad
// assembly does not hide the others. The response body is the number of manifests stored. CORS uses the same
// policy as the span route.

// Route that accepts manifests. CORS is required on this route only.
// Maximum length in characters of one manifest document. Longer entries are skipped.
// Maps POST /ingest/manifest. When requireCors is true, the route
// requires DevToolsIngestCors.PolicyName.
// The inspector application.
// True when DevToolsIngestCors.Add registered the policy.
// One store call per request, so the inspector raises Changed once rather than once per manifest.
#endregion

namespace TimeWarp.State.DevTools;

public static class ManifestIngestEndpoint
{
  public const string Route = "/ingest/manifest";

  public const int MaxManifestsPerRequest = 32;

  public const int MaxBodyBytes = 1_048_576;

  public const int MaxManifestLength = 524_288;

  public static void Map(WebApplication webApplication, bool requireCors = false)
  {
    ArgumentNullException.ThrowIfNull(webApplication);
    RouteHandlerBuilder routeHandlerBuilder = webApplication.MapPost(Route, IngestAsync).DisableAntiforgery();
    if (requireCors)
    {
      routeHandlerBuilder.RequireCors(DevToolsIngestCors.PolicyName);
    }
  }

  internal static async Task<IResult> IngestAsync
  (
    HttpRequest httpRequest,
    InspectorManifest inspectorManifest,
    CancellationToken cancellationToken
  )
  {
    if (!httpRequest.HasJsonContentType())
    {
      return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
    }

    if (httpRequest.ContentLength is > MaxBodyBytes)
    {
      return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
    }

    IHttpMaxRequestBodySizeFeature? httpMaxRequestBodySizeFeature = httpRequest.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
    if (httpMaxRequestBodySizeFeature is { IsReadOnly: false })
    {
      httpMaxRequestBodySizeFeature.MaxRequestBodySize = MaxBodyBytes;
    }

    ManifestIngestDocument? manifestIngestDocument;
    try
    {
      manifestIngestDocument = await JsonSerializer.DeserializeAsync
      (
        httpRequest.Body,
        ManifestIngestJsonContext.Default.ManifestIngestDocument,
        cancellationToken
      );
    }
    catch (JsonException)
    {
      return Results.BadRequest();
    }
    catch (BadHttpRequestException badHttpRequestException) when (badHttpRequestException.StatusCode == StatusCodes.Status413PayloadTooLarge)
    {
      return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
    }

    IReadOnlyList<string?>? manifests = manifestIngestDocument?.Manifests;
    if (manifests is null || !IngestSchema.IsAccepted(manifestIngestDocument!.SchemaVersion))
    {
      return Results.BadRequest();
    }

    List<StateManifest> parsed = [];
    int limit = Math.Min(manifests.Count, MaxManifestsPerRequest);
    for (int index = 0; index < limit; index++)
    {
      if (TryParse(manifests[index], out StateManifest? stateManifest))
      {
        parsed.Add(stateManifest);
      }
    }

    return Results.Ok(inspectorManifest.SetAll(parsed));
  }

  internal static bool TryParse(string? json, [NotNullWhen(true)] out StateManifest? stateManifest)
  {
    stateManifest = null;
    if (string.IsNullOrWhiteSpace(json) || json.Length > MaxManifestLength)
    {
      return false;
    }

    try
    {
      stateManifest = StateManifest.Parse(json);
      return true;
    }
    catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException)
    {
      return false;
    }
  }
}
