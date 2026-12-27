#region Purpose
// E2E test: the Go Back page's buttons navigate back one and two pages through RouteState history.
#endregion

#region Design
// Static Home may have no entry if the outgoing title was disposed before the read completed.
// MSTest + Playwright PageTest against the running test app (Configuration.GetSutBaseUrl). TestGoBack checks Server
// mode first, waits for the WASM bundle, reloads, and repeats in WebAssembly mode. It builds the history by clicking
// nav links (home, Change Route, Counter, JavaScript Interop, Go Back) and waits for each destination to become interactive.

// Delay responses in Server mode to exercise enhanced navigation while the old page is still visible.
// RouteState records titles asynchronously, so check the displayed history before using either button.
#endregion

namespace GoBackPageTests;

[TestClass]
public class GoBackTests : PageTest
{
  private string SutBaseUrl = null!;
  private ILocator GoBackButtonLocator = null!;
  private ILocator GoBackButton2Locator = null!;

  [TestInitialize]
  public async Task Initialize()
  {
    SutBaseUrl = Configuration.GetSutBaseUrl();
    await Page.GotoAsync($"{SutBaseUrl}/");

    GoBackButtonLocator = Page.Locator("[data-qa='go-back-button']");
    GoBackButton2Locator = Page.Locator("[data-qa='go-back-button-2']");
  }

  [TestMethod]
  public async Task TestGoBack()
  {
    const string delayedRoutes = "**/{CounterPage,GoBackPage}";
    await Page.RouteAsync(delayedRoutes, async route =>
    {
      await Task.Delay(300);
      await route.ContinueAsync();
    });
    await ValidateGoBack(RenderModes.Server);
    await Page.UnrouteAsync(delayedRoutes);

    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();

    await ValidateGoBack(RenderModes.Wasm);
  }

  [TestMethod]
  public async Task DelayedHomeDoesNotInheritCounterTitle()
  {
    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();
    await PageUtilities.WaitForInteractiveNavMenuAsync(Page);
    await Page.ClickAsync("a[href='/CounterPage']");
    await PageUtilities.WaitForDestinationAsync(this, Page, $"{SutBaseUrl}/CounterPage", "Counter Page", RenderModes.Wasm);

    await Page.RouteAsync($"{SutBaseUrl}/", async route =>
    {
      await Task.Delay(500);
      await route.ContinueAsync();
    });
    await Page.ClickAsync("nav a[href='']");
    await Expect(Page.Locator("[data-qa='HomeHeader']")).ToBeVisibleAsync();
    await Page.ClickAsync("a[href='/GoBackPage']");
    await PageUtilities.WaitForDestinationAsync(this, Page, $"{SutBaseUrl}/GoBackPage", "Go Back Page", RenderModes.Wasm);

    ILocator historyLocator = Page.Locator("h4:text-is('Route Stack') ~ div");
    await Expect(historyLocator).ToContainTextAsync(new[]
    {
      $"Go Back Page ({SutBaseUrl}/GoBackPage)",
      $"Counter Page ({SutBaseUrl}/CounterPage)"
    });
    await Expect(historyLocator.Filter(new() { HasText = $"Counter Page ({SutBaseUrl}/)" })).ToHaveCountAsync(0);
  }

  private async Task ValidateGoBack(string expectedCurrentMode)
  {
    await Page.GotoAsync($"{SutBaseUrl}/");

    await PageUtilities.WaitForInteractiveNavMenuAsync(Page);
    await Navigate("ChangeRoutePage", "Change Route Page");
    await Navigate("CounterPage", "Counter Page");
    await Navigate("JavaScriptInteropPage", "JavaScript Interop Test");
    await NavigateToGoBack();

    await GoBackButtonLocator.ClickAsync();
    await WaitForDestination("JavaScriptInteropPage", "JavaScript Interop Test");
    await NavigateToGoBack();

    await GoBackButton2Locator.ClickAsync();
    await WaitForDestination("CounterPage", "Counter Page");

    Task WaitForDestination(string route, string heading) =>
      PageUtilities.WaitForDestinationAsync(this, Page, $"{SutBaseUrl}/{route}", heading, expectedCurrentMode);

    async Task Navigate(string route, string heading)
    {
      await Page.ClickAsync($"a[href='/{route}']");
      await WaitForDestination(route, heading);
    }

    async Task NavigateToGoBack()
    {
      await Navigate("GoBackPage", "Go Back Page");
      ILocator routeStackLocator = Page.Locator("h4:text-is('Route Stack') ~ div");
      await Expect(routeStackLocator).ToContainTextAsync(new[]
      {
        $"Go Back Page ({SutBaseUrl}/GoBackPage)",
        $"JavaScript Interop Test ({SutBaseUrl}/JavaScriptInteropPage)",
        $"Counter Page ({SutBaseUrl}/CounterPage)",
        $"Change Route Page ({SutBaseUrl}/ChangeRoutePage)"
      });
    }
  }
}
