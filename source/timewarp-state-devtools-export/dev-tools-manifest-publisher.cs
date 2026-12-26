#region Purpose
// Publish the inspected app's manifests without delaying host startup.
#endregion

#region Design
// BackgroundService cancels the retry delay and in-flight post on shutdown.
// Five attempts with two-second timeouts and half-second gaps take at most
// about twelve seconds. Assemblies without generated states contribute nothing.
// A null publish result means there is no manifest to retry.
#endregion

namespace TimeWarp.State.DevTools.Export;

public sealed class DevToolsManifestPublisher : BackgroundService
{
  private readonly HttpClient HttpClient;
  private readonly Uri IngestUri;
  private readonly Assembly[] Assemblies;
  private readonly IngestLog IngestLog;

  public DevToolsManifestPublisher(Uri ingestUri, IEnumerable<Assembly> assemblies)
    : this(ingestUri, assemblies, null)
  {
  }

  internal DevToolsManifestPublisher(Uri ingestUri, IEnumerable<Assembly> assemblies, ILogger? logger)
  {
    ArgumentNullException.ThrowIfNull(ingestUri);
    ArgumentNullException.ThrowIfNull(assemblies);
    if (!ingestUri.IsAbsoluteUri)
    {
      throw new ArgumentException("Ingest URI must be absolute.", nameof(ingestUri));
    }

    IngestUri = ingestUri;
    IngestLog = new(ingestUri, logger);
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

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    for (int attempt = 0; attempt < 5; attempt++)
    {
      if (attempt > 0)
      {
        await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken).ConfigureAwait(false);
      }

      if (await TryPublishAsync(stoppingToken).ConfigureAwait(false) is not false)
      {
        return;
      }
    }
  }

  internal async Task<bool> PublishAsync(CancellationToken cancellationToken) =>
    await TryPublishAsync(cancellationToken).ConfigureAwait(false) == true;


  private async Task<bool?> TryPublishAsync(CancellationToken cancellationToken)
  {
    try
    {
      List<string> manifests = CollectManifests(Assemblies);
      if (manifests.Count == 0)
      {
        return null;
      }

      ManifestIngestDocument manifestIngestDocument = new()
      {
        SchemaVersion = IngestSchema.CurrentVersion,
        Manifests = manifests
      };
      string json = JsonSerializer.Serialize(manifestIngestDocument, ManifestIngestJsonContext.Default.ManifestIngestDocument);
      using IDisposable suppressionDisposable = SuppressInstrumentationScope.Begin();
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, IngestUri)
      {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
      };
      using HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
      return !cancellationToken.IsCancellationRequested && IngestLog.Record(httpResponseMessage);
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
      if (!cancellationToken.IsCancellationRequested)
      {
        IngestLog.Failure("Manifest post failed.", exception);
      }

      return false;
    }
  }

  public override void Dispose()
  {
    base.Dispose();
    HttpClient.Dispose();
  }
}
