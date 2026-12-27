#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package TimeWarp.Nuru
#:package Microsoft.Playwright
#:property EnablePreviewFeatures=true
#:property JsonSerializerIsReflectionEnabledByDefault=true
#:include e2e-sut-host.cs

#region Purpose
// Start Release samples and verify server assets and WebAssembly rendering in E2E's Chromium.
#endregion

#region Design
// Standalone WebAssembly apps reference DevServer. Match hosted clients to the server
// that references them so renaming a host cannot silently drop its browser check.
// Auto prerenders and can use a server circuit on first load. Wait for Blazor to cache
// its resources, then require an interactive counter with server negotiation blocked.
// Retry clicks until hydration attaches the handler and the count changes.
// The telemetry counter disables prerendering, so its heading proves the browser booted .NET.
// Reuse the E2E process pump for bounded readiness, failure logs and process-tree cleanup.
#endregion

using System.Xml.Linq;
using Microsoft.Playwright;

Dictionary<string, XDocument> projects = args.ToDictionary(path => Path.GetFullPath(path), path => XDocument.Load(path));
List<string> consoles = [];
List<(string Project, bool Server, string? Route)> sites = [];
Dictionary<string, string> hostedRoutes = [];

foreach ((string project, XDocument documentXDocument) in projects)
{
  string name = Path.GetFileNameWithoutExtension(project);
  switch ((string?)documentXDocument.Root?.Attribute("Sdk"))
  {
    case "Microsoft.NET.Sdk" when name is "sample-04-apphost" or "sample-09-generator":
      WriteLine($"Build only: {name}");
      break;
    case "Microsoft.NET.Sdk" when documentXDocument.Descendants("OutputType").Any(outputXElement => outputXElement.Value == "Exe"):
      consoles.Add(project);
      break;
    case "Microsoft.NET.Sdk.Web":
      sites.Add((project, true, null));
      break;
    case "Microsoft.NET.Sdk.BlazorWebAssembly":
      if (documentXDocument.Descendants("PackageReference").Any(referenceXElement =>
        (string?)referenceXElement.Attribute("Include") == "Microsoft.AspNetCore.Components.WebAssembly.DevServer"))
      {
        sites.Add((project, false, "/"));
      }
      else
      {
        hostedRoutes.Add(project, name switch
        {
          "sample-04-wasm" => "/counter-wasm",
          "sample-00-auto-client" => "/counter",
          _ => throw new E2eStepFailedException($"No hosted route for {project}.")
        });
      }

      break;
    default:
      throw new E2eStepFailedException($"No startup check for {project}.");
  }
}

foreach ((string client, string route) in hostedRoutes)
{
  int index = sites.FindIndex(site => site.Server && projects[site.Project].Descendants("ProjectReference")
    .Any(referenceXElement => referenceXElement.Attribute("Include")?.Value is string include
      && Path.GetFullPath(include.Replace('\\', '/'), Path.GetDirectoryName(site.Project)!) == client));
  if (index < 0 || sites[index].Route is not null)
  {
    throw new E2eStepFailedException($"Expected a dedicated sample host for {client}.");
  }

  sites[index] = (sites[index].Project, true, route);
}

foreach (string console in consoles)
{
  WriteLine($"Running {console}...");
  int result = await DotNet.Builder()
    .WithArguments(["run", "--project", console, "--no-build", "--configuration", "Release", "--no-launch-profile"])
    .WithNoValidation()
    .RunAsync();
  if (result != 0)
  {
    WriteLine($"{console} exited with {result}.");
    return result;
  }
}

string output = Directory.CreateDirectory("artifacts/sample-smoke").FullName;
using IPlaywright playwright = await Playwright.CreateAsync();
await using IBrowser browser = await playwright.Chromium.LaunchAsync();
using HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

foreach ((string project, bool server, string? route) in sites)
{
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

    if (route is not null)
    {
      IPage page = await browser.NewPageAsync();
      System.Collections.Concurrent.ConcurrentQueue<string> errors = new();
      page.PageError += (_, error) =>
      {
        errors.Enqueue(error);
        WriteLine(error);
      };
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
      if (route == "/counter")
      {
        await page.WaitForFunctionAsync("() => !!localStorage.getItem('blazor-resource-hash')");
        await CheckBrowserAsync(page, errors);
        await page.RouteAsync("**/_blazor/**", requestRoute => requestRoute.AbortAsync());
        await page.ReloadAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Current count: 3");
        await page.WaitForFunctionAsync("""
          () => {
            const status = document.querySelector('[role=status]');
            if (status.textContent.trim() !== 'Current count: 3') return true;
            document.querySelector('button.btn-primary').click();
            return false;
          }
          """, null, new() { PollingInterval = 250 });
        await Assertions.Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Current count: 8");
      }

      await CheckBrowserAsync(page, errors);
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

return 0;

static async Task CheckBrowserAsync(IPage page, System.Collections.Concurrent.ConcurrentQueue<string> errors)
{
  if (await page.Locator("#blazor-error-ui").IsVisibleAsync() || !errors.IsEmpty)
  {
    throw new E2eStepFailedException($"Blazor error UI or page exception at {page.Url}: {string.Join(Environment.NewLine, errors)}");
  }
}

static int GetFreePort()
{
  using System.Net.Sockets.TcpListener tcpListener = new(System.Net.IPAddress.Loopback, 0);
  tcpListener.Start();
  return ((System.Net.IPEndPoint)tcpListener.LocalEndpoint).Port;
}
