#region Purpose
// E2E test: dispatching IncrementCount from JavaScript updates CounterState on the page.
#endregion

#region Design
// MSTest + Playwright PageTest against the running test app (Configuration.GetSutBaseUrl). Each test checks Server
// mode first, waits for the WASM bundle, reloads, and repeats in WebAssembly mode. It waits for
// window.TimeWarpState.jsonRequestHandler before clicking; the count goes from 3 to 10.

// Navigate to the JavaScript Interop page
// Define the locators for the render modes and counter state
// Validate Server Side
// Reload
// Validate in Wasm
#endregion

namespace JavaScriptInteropPageTests;

[TestClass]
public class JavaScriptInteropTests : PageTest
{
  private string SutBaseUrl = null!;
  private ILocator CounterStateCountLocator = null!;
  private ILocator IncrementButtonLocator = null!;

  [TestInitialize]
  public async Task Initialize()
  {
    SutBaseUrl = Configuration.GetSutBaseUrl();

    await Page.GotoAsync($"{SutBaseUrl}/JavaScriptInteropPage");

    CounterStateCountLocator = Page.Locator("[data-qa='counter-state-count']");
    IncrementButtonLocator = Page.Locator("[data-qa='increment-button']");
  }

  [TestMethod]
  public async Task TestJavaScriptInterop()
  {
    await ValidateJavaScript(RenderModes.Server);

    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();
    
    await ValidateJavaScript(RenderModes.Wasm);
  }
  private async Task ValidateJavaScript(string expectedCurrentMode)
  {
    await PageUtilities.ValidateRenderModesAsync(this, Page, expectedCurrentMode);
    await PageUtilities.WaitForJavaScriptInteropReadyAsync(Page);
    await ValidateCounterStateAsync("3");
    await IncrementButtonLocator.ClickAsync();
    await ValidateCounterStateAsync("10");
  }

  private async Task ValidateCounterStateAsync(string expectedCount)
  {
    await Expect(CounterStateCountLocator).ToHaveTextAsync(expectedCount);
  }
}
