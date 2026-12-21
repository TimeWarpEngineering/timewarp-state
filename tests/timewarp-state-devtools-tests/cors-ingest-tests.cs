#region Purpose
// Proves ingest CORS allows a configured Development origin and refuses everything else.
#endregion

#region Design
// The policy is read when the inspector host starts. Tests set TimeWarp:State:DevTools:CorsOrigins
// and clear TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS so the machine environment cannot widen the policy.
// A browser preflight from an allowed origin receives Access-Control-Allow-Private-Network. Production
// and an empty origin list register no policy, so a cross-origin browser post is not accepted.
// Allow headers are on POST /ingest/spans only. A non-ingest route gets none.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class DevToolsIngestCors_Should
{
  private const string AllowedOrigin = "https://wasm.example:8443";

  public static async Task AllowAConfiguredDevelopmentOrigin()
  {
    await WithOrigins(AllowedOrigin + "/counter", null, async webApplicationFactory =>
    {
      HttpResponseMessage httpResponseMessage = await PostAsync(webApplicationFactory, AllowedOrigin);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Headers.GetValues("Access-Control-Allow-Origin").ShouldContain(AllowedOrigin);
    });
  }

  public static async Task DenyAnOriginThatWasNotConfigured()
  {
    await WithOrigins(AllowedOrigin, null, async webApplicationFactory =>
    {
      HttpResponseMessage httpResponseMessage = await PostAsync(webApplicationFactory, "https://evil.example");
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Allows(httpResponseMessage, "https://evil.example").ShouldBeFalse();
    });
  }

  public static async Task AllowNothingWhenNoOriginIsConfigured()
  {
    await WithOrigins(null, null, async webApplicationFactory =>
    {
      HttpResponseMessage httpResponseMessage = await PostAsync(webApplicationFactory, AllowedOrigin);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Allows(httpResponseMessage, AllowedOrigin).ShouldBeFalse();
    });
  }

  public static async Task AllowNothingInProductionEvenWhenOriginsAreConfigured()
  {
    await WithOrigins(AllowedOrigin, Environments.Production, async webApplicationFactory =>
    {
      HttpResponseMessage httpResponseMessage = await PostAsync(webApplicationFactory, AllowedOrigin);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Allows(httpResponseMessage, AllowedOrigin).ShouldBeFalse();
    });
  }

  public static async Task AnswerAPrivateNetworkPreflightForAnAllowedOrigin()
  {
    await WithOrigins(AllowedOrigin, null, async webApplicationFactory =>
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Options, "/ingest/spans");
      httpRequestMessage.Headers.TryAddWithoutValidation("Origin", AllowedOrigin);
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Private-Network", "true");
      HttpResponseMessage httpResponseMessage = await webApplicationFactory.CreateClient().SendAsync(httpRequestMessage);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent);
      httpResponseMessage.Headers.GetValues("Access-Control-Allow-Origin").ShouldContain(AllowedOrigin);
      httpResponseMessage.Headers.GetValues("Access-Control-Allow-Private-Network").ShouldContain("true");
    });
  }

  public static async Task OmitPrivateNetworkAccessWhenThePolicyIsOff()
  {
    await WithOrigins(null, null, async webApplicationFactory =>
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Options, "/ingest/spans");
      httpRequestMessage.Headers.TryAddWithoutValidation("Origin", AllowedOrigin);
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Private-Network", "true");
      HttpResponseMessage httpResponseMessage = await webApplicationFactory.CreateClient().SendAsync(httpRequestMessage);
      httpResponseMessage.Headers.Contains("Access-Control-Allow-Private-Network").ShouldBeFalse();
      Allows(httpResponseMessage, AllowedOrigin).ShouldBeFalse();
    });
  }

  public static async Task LeaveAllowHeadersOffANonIngestRoute()
  {
    await WithOrigins(AllowedOrigin, null, async webApplicationFactory =>
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/");
      httpRequestMessage.Headers.TryAddWithoutValidation("Origin", AllowedOrigin);
      HttpResponseMessage httpResponseMessage = await webApplicationFactory.CreateClient().SendAsync(httpRequestMessage);
      httpResponseMessage.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
      httpResponseMessage.Headers.Contains("Access-Control-Allow-Private-Network").ShouldBeFalse();

      using HttpRequestMessage negotiateHttpRequestMessage = new(HttpMethod.Options, "/_blazor/negotiate");
      negotiateHttpRequestMessage.Headers.TryAddWithoutValidation("Origin", AllowedOrigin);
      negotiateHttpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
      negotiateHttpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
      negotiateHttpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Private-Network", "true");
      HttpResponseMessage negotiateResponseHttpResponseMessage = await webApplicationFactory.CreateClient().SendAsync(negotiateHttpRequestMessage);
      negotiateResponseHttpResponseMessage.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
      negotiateResponseHttpResponseMessage.Headers.Contains("Access-Control-Allow-Private-Network").ShouldBeFalse();
    });
  }

  public static async Task AcceptAPostThatSendsNoOrigin()
  {
    await WithOrigins(AllowedOrigin, null, async webApplicationFactory =>
    {
      using StringContent stringContent = new("""{"Spans":[]}""", Encoding.UTF8, "application/json");
      HttpResponseMessage httpResponseMessage = await webApplicationFactory.CreateClient().PostAsync("/ingest/spans", stringContent);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    });
  }

  private static bool Allows(HttpResponseMessage httpResponseMessage, string origin)
  {
    return httpResponseMessage.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values)
      && values.Contains(origin, StringComparer.Ordinal);
  }

  private static async Task<HttpResponseMessage> PostAsync(WebApplicationFactory<Program> webApplicationFactory, string origin)
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/ingest/spans")
    {
      Content = new StringContent("""{"Spans":[]}""", Encoding.UTF8, "application/json")
    };
    httpRequestMessage.Headers.TryAddWithoutValidation("Origin", origin);
    return await webApplicationFactory.CreateClient().SendAsync(httpRequestMessage);
  }

  private static async Task WithOrigins
  (
    string? origins,
    string? environment,
    Func<WebApplicationFactory<Program>, Task> action
  )
  {
    string? previous = Environment.GetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable);
    Environment.SetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable, null);
    try
    {
      await using WebApplicationFactory<Program> webApplicationFactory = new();
      WebApplicationFactory<Program> configuredWebApplicationFactory = webApplicationFactory.WithWebHostBuilder(webHostBuilder =>
      {
        if (environment is not null)
        {
          webHostBuilder.UseEnvironment(environment);
        }

        if (origins is not null)
        {
          webHostBuilder.UseSetting(DevToolsIngestCors.OriginsConfigurationKey, origins);
        }
      });
      await using (configuredWebApplicationFactory)
      {
        await action(configuredWebApplicationFactory);
      }
    }
    finally
    {
      Environment.SetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable, previous);
    }
  }
}
