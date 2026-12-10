#region Purpose
// Posts the inspected app's State manifests to the DevTools manifest endpoint once, at host start.
#endregion

#region Design
// A hosted service so the post happens after the app is configured and needs no call site beyond registration.
// StartAsync never throws and never waits on DevTools longer than the 2 second client timeout: a stopped
// inspector must not fail or slow the inspected app. Assemblies without a StateManifestAttribute contribute nothing,
// and with nothing to send no request is made. The attribute is read by type, not by name, which stays AOT safe.
// The post happens once and is not retried. A DevTools instance started after the app shows no manifest until the app
// restarts. Re-posting would need a retry loop or a DevTools pull, which this channel does not have yet.

// Hosted service that posts State manifests to POST /ingest/manifest when the host starts.
// Posts the manifests. Returns true when DevTools accepted them. Never throws.
#endregion

namespace TimeWarp.State.DevTools.Export;

public sealed class DevToolsManifestPublisher : IHostedService, IDisposable
{
  private readonly HttpClient HttpClient;
  private readonly Uri IngestUri;
  private readonly Assembly[] Assemblies;

  public DevToolsManifestPublisher(Uri ingestUri, IEnumerable<Assembly> assemblies)
  {
    ArgumentNullException.ThrowIfNull(ingestUri);
    ArgumentNullException.ThrowIfNull(assemblies);
    if (!ingestUri.IsAbsoluteUri)
    {
      throw new ArgumentException("Ingest URI must be absolute.", nameof(ingestUri));
    }

    IngestUri = ingestUri;
    Assemblies = assemblies.ToArray();
    HttpClient = new HttpClient
    {
      Timeout = TimeSpan.FromSeconds(2)
    };
  }

  internal static List<string> CollectManifests(IEnumerable<Assembly> assemblies)
  {
    List<string> manifests = [];
    foreach (Assembly assembly in assemblies)
    {
      StateManifestAttribute? stateManifestAttribute = assembly?.GetCustomAttribute<StateManifestAttribute>();
      if (stateManifestAttribute is not null && !string.IsNullOrWhiteSpace(stateManifestAttribute.Json))
      {
        manifests.Add(stateManifestAttribute.Json);
      }
    }

    return manifests;
  }

  internal async Task<bool> PublishAsync(CancellationToken cancellationToken)
  {
    try
    {
      List<string> manifests = CollectManifests(Assemblies);
      if (manifests.Count == 0)
      {
        return false;
      }

      ManifestIngestDocument manifestIngestDocument = new()
      {
        SchemaVersion = IngestSchema.CurrentVersion,
        Manifests = manifests
      };
      string json = JsonSerializer.Serialize(manifestIngestDocument, ManifestIngestJsonContext.Default.ManifestIngestDocument);
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, IngestUri)
      {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
      };
      using HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(httpRequestMessage, cancellationToken);
      return httpResponseMessage.IsSuccessStatusCode;
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
      return false;
    }
  }

  public async Task StartAsync(CancellationToken cancellationToken)
  {
    await PublishAsync(cancellationToken);
  }

  public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

  public void Dispose()
  {
    HttpClient.Dispose();
  }
}
