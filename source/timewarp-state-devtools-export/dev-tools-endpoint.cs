#region Purpose
// Share the DevTools endpoint contract between server and browser exporters.
#endregion

#region Design
// Readers decide how to handle an invalid address. Append relative routes under the
// supplied path base, even when the base has no trailing slash.
#endregion

namespace TimeWarp.State.DevTools.Export;

internal static class DevToolsEndpoint
{
  internal const string EnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";
  internal const string DiscoveryPath = "/_timewarp/state-devtools";

  internal static Uri? Parse(string? value) =>
    Uri.TryCreate(value?.Trim(), UriKind.Absolute, out Uri? uri) &&
    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
      ? uri
      : null;

  internal static Uri IngestUri(Uri baseUri) => Append(baseUri, "ingest/spans");

  internal static Uri ManifestIngestUri(Uri baseUri) => Append(baseUri, "ingest/manifest");

  internal static Uri DiscoveryUri(Uri baseUri) => Append(baseUri, DiscoveryPath.TrimStart('/'));

  private static Uri Append(Uri baseUri, string path)
  {
    ArgumentNullException.ThrowIfNull(baseUri);
    string prefix = baseUri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    return new Uri($"{prefix}/{path}", UriKind.Absolute);
  }
}
