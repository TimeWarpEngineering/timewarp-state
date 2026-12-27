#region Purpose
// Exercises the manifest publisher independently of the viewer.
#endregion

#region Design
// The inspected-app fixture declares a state and carries its generated manifest.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class DevToolsManifestPublisher_Should
{
  public static void BuildTheManifestIngestUri()
  {
    TimeWarpStateDevToolsExport.ManifestIngestUri(new Uri("http://localhost:5288")).AbsoluteUri
      .ShouldBe("http://localhost:5288/ingest/manifest");
    TimeWarpStateDevToolsExport.ManifestIngestUri(new Uri("http://localhost:5288/")).AbsoluteUri
      .ShouldBe("http://localhost:5288/ingest/manifest");
  }

  public static void RegisterNothingWithoutTheEndpointVariable()
  {
    WithEndpoint(null, () =>
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddTimeWarpStateDevToolsManifest(typeof(DevToolsManifestPublisher_Should).Assembly);
      serviceCollection.Count.ShouldBe(0);
    });
  }

  public static void RegisterNothingForAnInvalidEndpoint()
  {
    WithEndpoint("localhost:5288", () =>
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddTimeWarpStateDevToolsManifest(typeof(DevToolsManifestPublisher_Should).Assembly);
      serviceCollection.Count.ShouldBe(0);
    });
  }

  public static void RegisterAHostedServiceWithTheEndpointVariable()
  {
    WithEndpoint("http://localhost:5288", () =>
    {
      ServiceCollection serviceCollection = new();
      serviceCollection.AddTimeWarpStateDevToolsManifest(typeof(DevToolsManifestPublisher_Should).Assembly);
      serviceCollection.Count(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IHostedService)).ShouldBe(1);
    });
  }

  public static void ContributeNothingFromAnAssemblyWithoutAManifest()
  {
    DevToolsManifestPublisher.CollectManifests([typeof(string).Assembly]).ShouldBeEmpty();
  }

  public static void CollectTheManifestOfAnAssemblyWithStates()
  {
    DevToolsManifestPublisher.CollectManifests([typeof(InspectedApp.Program).Assembly]).Count.ShouldBe(1);
  }

  public static async Task NotThrowWhenDevToolsIsDown()
  {
    using DevToolsManifestPublisher devToolsManifestPublisher = new(new Uri("http://127.0.0.1:1/ingest/manifest"), [typeof(InspectedApp.Program).Assembly]);
    await devToolsManifestPublisher.StartAsync(CancellationToken.None);
    (await devToolsManifestPublisher.PublishAsync(CancellationToken.None)).ShouldBeFalse();
  }

  private static void WithEndpoint(string? value, Action action)
  {
    string? previous = Environment.GetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
    try
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, value);
      action();
    }
    finally
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, previous);
    }
  }
}
