#region Purpose
// Accepts POST /ingest/spans and appends captured spans to InspectorLog.
#endregion

#region Design
// Does not dispatch. The circuit hears InspectorLog.Changed and dispatches NoteDataChanged on its
// own store. InspectorCapture drops InspectorState here as well as in the exporter. The body is
// untrusted: JSON content type only, status 415, 1 MiB cap including chunked bodies, status 413, null-safe
// mapping, and snapshots capped at MaxSnapshotLength. A SchemaVersion that IngestSchema.IsAccepted refuses is
// status 400, the same answer as JSON the endpoint will not read; a missing SchemaVersion reads as version 1.
// Unknown JSON fields are ignored.

// Route that accepts span batches. CORS is required on this route only.
// Maps POST /ingest/spans. When requireCors is true, the route
// requires DevToolsIngestCors.PolicyName.
// The inspector application.
// True when DevToolsIngestCors.Add registered the policy.
#endregion

namespace TimeWarp.State.DevTools;

public static class SpanIngestEndpoint
{
  public const string Route = "/ingest/spans";

  public const int MaxSpansPerRequest = 512;

  public const int MaxBodyBytes = 1_048_576;

  public const int MaxSnapshotLength = 65_536;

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
    InspectorLog inspectorLog,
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

    SpanIngestDocument? spanIngestDocument;
    try
    {
      spanIngestDocument = await JsonSerializer.DeserializeAsync
      (
        httpRequest.Body,
        SpanIngestJsonContext.Default.SpanIngestDocument,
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

    IReadOnlyList<SpanIngestItem?>? spans = spanIngestDocument?.Spans;
    if (spans is null || !IngestSchema.IsAccepted(spanIngestDocument!.SchemaVersion))
    {
      return Results.BadRequest();
    }

    int accepted = 0;
    int limit = Math.Min(spans.Count, MaxSpansPerRequest);
    for (int index = 0; index < limit; index++)
    {
      SpanIngestItem? spanIngestItem = spans[index];
      if (spanIngestItem is null || !TryMap(spanIngestItem, out ActionLogEntry? actionLogEntry))
      {
        continue;
      }

      inspectorLog.Add(actionLogEntry);
      accepted++;
    }

    return Results.Ok(accepted);
  }

  internal static bool TryMap(SpanIngestItem spanIngestItem, out ActionLogEntry actionLogEntry)
  {
    ArgumentNullException.ThrowIfNull(spanIngestItem);
    string stateTypeName = Attribute(spanIngestItem, InspectorCapture.StateTypeTagName);
    string inspectorTag = Attribute(spanIngestItem, InspectorCapture.InspectorTagName);
    if (!InspectorCapture.ShouldCapture(stateTypeName, inspectorTag))
    {
      actionLogEntry = null!;
      return false;
    }

    string actionName = Attribute(spanIngestItem, InspectorCapture.ActionTagName);
    if (actionName.Length == 0)
    {
      actionName = spanIngestItem.Name ?? "";
    }

    IReadOnlyDictionary<string, string> attributes = CopyAttributes(spanIngestItem);
    string kind = Attribute(spanIngestItem, InspectorCapture.KindTagName);
    if (kind.Length == 0 && string.Equals(actionName, InspectorCapture.InitKind, StringComparison.Ordinal))
    {
      kind = InspectorCapture.InitKind;
    }

    (string? snapshotJson, string? snapshotKind, bool snapshotTruncated) = LatestSnapshot(spanIngestItem);
    DateTime startTimeUtc = spanIngestItem.StartTimeUnixMilliseconds <= 0
      ? DateTime.UnixEpoch
      : DateTimeOffset.FromUnixTimeMilliseconds(spanIngestItem.StartTimeUnixMilliseconds).UtcDateTime;

    actionLogEntry = new ActionLogEntry
    {
      Sequence = 0,
      Name = spanIngestItem.Name ?? "",
      ActionName = actionName,
      StateTypeName = stateTypeName,
      Status = spanIngestItem.Status ?? "",
      DurationMilliseconds = spanIngestItem.DurationMilliseconds,
      StartTimeUtc = startTimeUtc,
      SpanId = spanIngestItem.SpanId ?? "",
      SnapshotJson = snapshotJson,
      SnapshotKind = snapshotKind,
      SnapshotTruncated = snapshotTruncated,
      Kind = kind,
      StoreId = Attribute(spanIngestItem, InspectorCapture.StoreTagName),
      Render = Attribute(spanIngestItem, InspectorCapture.RenderTagName),
      Runtime = Attribute(spanIngestItem, InspectorCapture.RuntimeTagName),
      Attributes = attributes
    };
    return true;
  }

  private static IReadOnlyDictionary<string, string> CopyAttributes(SpanIngestItem spanIngestItem)
  {
    if (spanIngestItem.Attributes is null || spanIngestItem.Attributes.Count == 0)
    {
      return ImmutableDictionary<string, string>.Empty;
    }

    ImmutableDictionary<string, string>.Builder builder =
      ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
    foreach (KeyValuePair<string, string> keyValuePair in spanIngestItem.Attributes)
    {
      if (keyValuePair.Value is null)
      {
        continue;
      }

      builder[keyValuePair.Key] = keyValuePair.Value;
    }

    return builder.ToImmutable();
  }

  private static string Attribute(SpanIngestItem spanIngestItem, string name)
  {
    if (spanIngestItem.Attributes is not null && spanIngestItem.Attributes.TryGetValue(name, out string? value) && value is not null)
    {
      return value;
    }

    return "";
  }

  private static (string? Json, string? Kind, bool Truncated) LatestSnapshot(SpanIngestItem spanIngestItem)
  {
    string? json = null;
    string? kind = null;
    bool truncated = false;
    foreach (SpanIngestEvent? spanIngestEvent in spanIngestItem.Events ?? [])
    {
      if (spanIngestEvent is null || spanIngestEvent.Attributes is null)
      {
        continue;
      }

      if
      (
        !string.Equals(spanIngestEvent.Name, InspectorCapture.SnapshotEventName, StringComparison.Ordinal)
        && !string.Equals(spanIngestEvent.Name, InspectorCapture.DiffEventName, StringComparison.Ordinal)
      )
      {
        continue;
      }

      if (!spanIngestEvent.Attributes.TryGetValue(InspectorCapture.SnapshotJsonTagName, out string? eventJson))
      {
        continue;
      }

      json = eventJson ?? "";
      kind = spanIngestEvent.Name;
      truncated = spanIngestEvent.Attributes.TryGetValue(InspectorCapture.SnapshotTruncatedTagName, out string? truncatedText)
        && string.Equals(truncatedText, "true", StringComparison.OrdinalIgnoreCase);
      if (json.Length > MaxSnapshotLength)
      {
        json = json[..MaxSnapshotLength];
        truncated = true;
      }
    }

    return (json, kind, truncated);
  }
}
