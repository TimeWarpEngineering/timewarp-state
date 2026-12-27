#region Purpose
// Proves the hosted app tells a Development browser the inspector origin and hides that route otherwise.
#endregion

#region Design
// The route lives on the inspected server, not on the inspector. These tests start a TestServer host
// that only maps MapTimeWarpStateDevToolsClientConfig. Development with the env var returns camelCase
// JSON. Development without it returns 204. Production does not map the route. A loopback collector
// is advertised only to a loopback app origin. A remote origin, given directly or through
// X-Forwarded-Host, gets 204. A remote collector is advertised to any origin.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class TimeWarpStateDevToolsClientConfigEndpoint_Should
{
  public static async Task ReturnTheTrimmedOriginInDevelopment()
  {
    await WithEndpoint("  http://localhost:5288  ", Environments.Development, async httpClient =>
    {
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldContain("\"endpoint\":\"http://localhost:5288\"");
    });
  }

  public static async Task ReturnNoContentWhenTheEndpointIsUnset()
  {
    await WithEndpoint(null, Environments.Development, async httpClient =>
    {
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    });
  }

  public static async Task ReturnNoContentForAnInvalidEndpoint()
  {
    await WithEndpoint("localhost:5288", Environments.Development, async httpClient =>
    {
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    });
  }

  public static async Task LeaveTheRouteUnmappedOutsideDevelopment()
  {
    await WithEndpoint("http://localhost:5288", Environments.Production, async httpClient =>
    {
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    });
  }

  public static async Task ReturnNoContentForALoopbackCollectorOnARemoteOrigin()
  {
    string[] loopbackCollectors = ["http://localhost:46617", "http://127.0.0.1:46617", "http://[::1]:46617"];
    foreach (string loopbackCollector in loopbackCollectors)
    {
      await WithEndpoint(loopbackCollector, Environments.Development, async httpClient =>
      {
        httpClient.BaseAddress = new Uri("https://arch.timewarp.work");
        HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent, loopbackCollector);
      });
    }
  }

  public static async Task ReturnNoContentForALoopbackCollectorBehindAForwardedRemoteHost()
  {
    await WithEndpoint
    (
      "http://localhost:46617",
      Environments.Development,
      async httpClient =>
      {
        using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, TimeWarpStateDevToolsClientConfigEndpoint.Path);
        httpRequestMessage.Headers.Add("X-Forwarded-Host", "arch.timewarp.work");
        httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
        HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent);
      },
      useForwardedHeaders: true
    );
  }

  public static async Task AdvertiseALoopbackCollectorToALoopbackOrigin()
  {
    string[] loopbackOrigins = ["http://localhost:5086", "http://127.0.0.1:5086", "http://[::1]:5086"];
    foreach (string loopbackOrigin in loopbackOrigins)
    {
      await WithEndpoint("http://[::1]:46617", Environments.Development, async httpClient =>
      {
        httpClient.BaseAddress = new Uri(loopbackOrigin);
        HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, loopbackOrigin);
        string body = await httpResponseMessage.Content.ReadAsStringAsync();
        body.ShouldContain("\"endpoint\":\"http://[::1]:46617\"");
      });
    }
  }

  public static async Task AdvertiseARemoteCollectorToARemoteOrigin()
  {
    await WithEndpoint("https://collector.timewarp.work", Environments.Development, async httpClient =>
    {
      httpClient.BaseAddress = new Uri("https://arch.timewarp.work");
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldContain("\"endpoint\":\"https://collector.timewarp.work\"");
    });
  }

  public static async Task ReturnNoContentWhenTheEndpointIsUnsetOnARemoteOrigin()
  {
    await WithEndpoint(null, Environments.Development, async httpClient =>
    {
      httpClient.BaseAddress = new Uri("https://arch.timewarp.work");
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(TimeWarpStateDevToolsClientConfigEndpoint.Path);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    });
  }

  private static async Task WithEndpoint
  (
    string? value,
    string environmentName,
    Func<HttpClient, Task> action,
    bool useForwardedHeaders = false
  )
  {
    string? previous = Environment.GetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
    Environment.SetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, value);
    try
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder
      (
        new WebApplicationOptions
        {
          ApplicationName = "TimeWarp.State.DevTools.Tests",
          EnvironmentName = environmentName
        }
      );
      webApplicationBuilder.WebHost.UseTestServer();
      WebApplication webApplication = webApplicationBuilder.Build();
      if (useForwardedHeaders)
      {
        ForwardedHeadersOptions forwardedHeadersOptions = new()
        {
          ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto
        };
        forwardedHeadersOptions.KnownIPNetworks.Clear();
        forwardedHeadersOptions.KnownProxies.Clear();
        webApplication.UseForwardedHeaders(forwardedHeadersOptions);
      }

      webApplication.MapTimeWarpStateDevToolsClientConfig();
      await webApplication.StartAsync();
      try
      {
        await action(webApplication.GetTestClient());
      }
      finally
      {
        await webApplication.StopAsync();
        await webApplication.DisposeAsync();
      }
    }
    finally
    {
      Environment.SetEnvironmentVariable(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable, previous);
    }
  }
}
