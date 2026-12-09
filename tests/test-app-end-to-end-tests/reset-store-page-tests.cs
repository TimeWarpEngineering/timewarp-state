#region Purpose
// E2E test: the Reset Store button clears the store and returns to the home page.
#endregion

#region Design
// MSTest + Playwright PageTest against the running test app (Configuration.GetSutBaseUrl). Each test checks Server
// mode first, waits for the WASM bundle, reloads, and repeats in WebAssembly mode.

// Navigate to the Reset Store page
// Define the locators for the reset store button
// Validate Server Side
// Reload
// Validate in Wasm
// Click the reset store button
// Validate that the route changes to the home page
#endregion

namespace ResetStorePageTests;

[TestClass]
public class ResetStoreTests : PageTest
{
  private string SutBaseUrl = null!;
  private ILocator ResetStoreButtonLocator = null!;

  [TestInitialize]
  public async Task Initialize()
  {
    SutBaseUrl = Configuration.GetSutBaseUrl();

    await Page.GotoAsync($"{SutBaseUrl}/ResetStorePage");

    ResetStoreButtonLocator = Page.Locator("[data-qa='reset-store-button']");
  }

  [TestMethod]
  public async Task TestResetStore()
  {
    await ValidateResetStore(RenderModes.Server);
    
    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();
    await Page.GotoAsync($"{SutBaseUrl}/ResetStorePage");
    
    await ValidateResetStore(RenderModes.Wasm);
  }

  private async Task ValidateResetStore(string expectedCurrentMode)
  {
    await PageUtilities.ValidateRenderModesAsync(this, Page, expectedCurrentMode);

    await ResetStoreButtonLocator.ClickAsync();

    await Expect(Page).ToHaveURLAsync($"{SutBaseUrl}/");
  }
}
