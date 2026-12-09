#region Purpose
// E2E test: the Change Route page's button navigates to the home page.
#endregion

#region Design
// MSTest + Playwright PageTest against the running test app (Configuration.GetSutBaseUrl). Each test checks Server
// mode first, waits for the WASM bundle, reloads, and repeats in WebAssembly mode.

// Navigate to the Change Route page
// Define the locators for the change route button
// Validate Server Side
// Reload
// Validate in Wasm
// Click the change route button
// Validate that the route changes to the home page
#endregion

namespace ChangeRoutePageTests;

[TestClass]
public class ChangeRouteTests : PageTest
{
  private string SutBaseUrl = null!;
  private ILocator ChangeRouteButtonLocator = null!;

  [TestInitialize]
  public async Task Initialize()
  {
    SutBaseUrl = Configuration.GetSutBaseUrl();

    await Page.GotoAsync($"{SutBaseUrl}/ChangeRoutePage");

    ChangeRouteButtonLocator = Page.Locator("[data-qa='change-route-button']");
  }

  [TestMethod]
  public async Task TestChangeRoute()
  {
    await ValidateChangeRoute(RenderModes.Server);

    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();
    await Page.GotoAsync($"{SutBaseUrl}/ChangeRoutePage");
    
    await ValidateChangeRoute(RenderModes.Wasm);
  }

  private async Task ValidateChangeRoute(string expectedCurrentMode)
  {
    await PageUtilities.ValidateRenderModesAsync(this, Page, expectedCurrentMode);

    await ChangeRouteButtonLocator.ClickAsync();

    await Expect(Page).ToHaveURLAsync($"{SutBaseUrl}/");
  }
}
