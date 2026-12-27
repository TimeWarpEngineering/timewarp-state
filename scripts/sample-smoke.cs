#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Nuru
#:package Microsoft.Playwright
#:property EnablePreviewFeatures=true
#:property JsonSerializerIsReflectionEnabledByDefault=true
#:include e2e-sut-host.cs

#region Purpose
// Start Release samples and verify server assets and WebAssembly rendering in E2E's Chromium.
#endregion

#region Design
// Standalone WebAssembly apps reference DevServer. Hosted clients run through their server.
// The telemetry counter disables prerendering, so its heading proves the browser booted .NET.
// Reuse the E2E process pump for bounded readiness, failure logs and process-tree cleanup.
#endregion

using System.Xml.Linq;
using Microsoft.Playwright;

string output = Directory.CreateDirectory("artifacts/sample-smoke").FullName;
using IPlaywright playwright = await Playwright.CreateAsync();
await using IBrowser browser = await playwright.Chromium.LaunchAsync();
using HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

foreach (string project in args)
{
  XDocument projectXDocument = XDocument.Load(project);
  string? sdk = (string?)projectXDocument.Root?.Attribute("Sdk");
  bool server = sdk == "Microsoft.NET.Sdk.Web";
  if (!server && (sdk != "Microsoft.NET.Sdk.BlazorWebAssembly"
    || !projectXDocument.Descendants("PackageReference").Any(referenceXElement =>
      (string?)referenceXElement.Attribute("Include") == "Microsoft.AspNetCore.Components.WebAssembly.DevServer")))
  {
    continue;
  }

  string name = Path.GetFileNameWithoutExtension(project);
  string url = $"http://127.0.0.1:{GetFreePort()}";
  WriteLine($"Starting {name} at {url}...");
  await using SutHost sutHost = SutHost.StartSample(output, project, url, server ? "Production" : "Development", name);
  try
  {
    await sutHost.WaitUntilReadyAsync(TimeSpan.FromSeconds(45));
    if (server)
    {
      string html = await httpClient.GetStringAsync($"{url}/");
      using HttpResponseMessage scriptHttpResponseMessage = await httpClient.GetAsync($"{url}/_framework/blazor.web.js");
      scriptHttpResponseMessage.EnsureSuccessStatusCode();
      if (!html.Contains("blazor.web.js", StringComparison.Ordinal)
        || scriptHttpResponseMessage.Content.Headers.ContentType?.MediaType?.Contains("javascript", StringComparison.OrdinalIgnoreCase) != true)
      {
        throw new E2eStepFailedException($"{name} did not serve a Blazor page and JavaScript.");
      }
    }

    string? route = name switch
    {
      "sample-04-server" => "/counter-wasm",
      "sample-00-auto" => "/counter",
      _ => server ? null : "/"
    };
    if (route is not null)
    {
      IPage page = await browser.NewPageAsync();
      page.PageError += (_, error) => WriteLine(error);
      WriteLine($"Opening {url}{route} in Chromium...");
      IResponse? response = await page.GotoAsync(url + route);
      if (response?.Ok != true)
      {
        throw new E2eStepFailedException($"{name} returned {response?.Status} for {route}.");
      }

      string selector = route switch
      {
        "/counter-wasm" => "h1:text-is('WASM counter')",
        "/counter" => "h1:text-is('Counter')",
        _ => "#app h1"
      };
      await page.Locator(selector).First.WaitForAsync();
      await page.CloseAsync();
    }

    sutHost.ThrowIfExited();
  }
  catch
  {
    await sutHost.DisplayLogsAsync();
    throw;
  }
}

static int GetFreePort()
{
  using System.Net.Sockets.TcpListener tcpListener = new(System.Net.IPAddress.Loopback, 0);
  tcpListener.Start();
  return ((System.Net.IPEndPoint)tcpListener.LocalEndpoint).Port;
}
