#region Purpose
// E2E test: the Go Back page's buttons navigate back one and two pages through RouteState history.
#endregion

#region Design
// MSTest + Playwright PageTest against the running test app (Configuration.GetSutBaseUrl). Each test checks Server
// mode first, waits for the WASM bundle, reloads, and repeats in WebAssembly mode. It builds the history by clicking
// nav links (home, Change Route, Counter, JavaScript Interop, Go Back) and waits for network idle after each.

// Define the locators for the go back buttons
// Validate Server Side
// Reload
// Validate in Wasm
// Start from the home page
// Navigate through the app using links or programmatic navigation
// Click the go back button and validate the route
// Navigate back to the Go Back page
// Click the go back button 2 and validate the route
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
    await ValidateGoBack(RenderModes.Server);

    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();

    await ValidateGoBack(RenderModes.Wasm);
  }

  private async Task ValidateGoBack(string expectedCurrentMode)
  {
    await Page.GotoAsync($"{SutBaseUrl}/");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await Page.ClickAsync("a[href='/ChangeRoutePage']");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await Page.ClickAsync("a[href='/CounterPage']");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await Page.ClickAsync("a[href='/JavaScriptInteropPage']");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await Page.ClickAsync("a[href='/GoBackPage']");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await PageUtilities.ValidateRenderModesAsync(this, Page, expectedCurrentMode);

    await GoBackButtonLocator.ClickAsync();
    await Expect(Page).ToHaveURLAsync($"{SutBaseUrl}/JavaScriptInteropPage");

    await Page.ClickAsync("a[href='/GoBackPage']");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await GoBackButton2Locator.ClickAsync();
    await Expect(Page).ToHaveURLAsync($"{SutBaseUrl}/CounterPage");
  }
}
