#region Purpose
// E2E test: client- and server-side exceptions in actions don't change CounterState.Guid or crash the UI.
#endregion

#region Design
// MSTest + Playwright PageTest against the running test app (Configuration.GetSutBaseUrl). Each test checks Server
// mode first, waits for the WASM bundle, reloads, and repeats in WebAssembly mode. An unchanged Guid shows
// StateTransactionBehavior restored the pre-action clone.

// Navigate to the Exception page
// Define the locators for the render modes and counter state
// Validate Server Side
// Reload
// Validate in Wasm
// Throw client-side exception and validate
// Throw server-side exception and validate
#endregion

namespace ThrowExceptionPageTests;

[TestClass]
public class ThrowExceptionTests : PageTest
{
  private string SutBaseUrl = null!;
  private ILocator CounterStateGuidLocator = null!;
  private ILocator ThrowClientSideExceptionButtonLocator = null!;
  private ILocator ThrowServerSideExceptionButtonLocator = null!;

  [TestInitialize]
  public async Task Initialize()
  {
    SutBaseUrl = Configuration.GetSutBaseUrl();

    await Page.GotoAsync($"{SutBaseUrl}/ThrowExceptionPage");

    CounterStateGuidLocator = Page.Locator("[data-qa='counter-state-guid']");
    ThrowClientSideExceptionButtonLocator = Page.Locator("[data-qa='throw-client-side-exception']");
    ThrowServerSideExceptionButtonLocator = Page.Locator("[data-qa='throw-server-side-exception']");
  }

  [TestMethod]
  public async Task TestThrowException()
  {
    await ValidateExceptionHandling(RenderModes.Server);

    await PageUtilities.WaitTillBlazorWasmIsDownloadedAsync(Page);
    await Page.ReloadAsync();
    
    await ValidateExceptionHandling(RenderModes.Wasm);
  }

  private async Task ValidateExceptionHandling(string expectedCurrentMode)
  {
    await PageUtilities.ValidateRenderModesAsync(this, Page, expectedCurrentMode);

    string? initialGuid = await CounterStateGuidLocator.TextContentAsync();
    initialGuid.ShouldNotBeNull();
    
    await ThrowClientSideExceptionButtonLocator.ClickAsync();
    await Expect(CounterStateGuidLocator).ToHaveTextAsync(initialGuid!);

    await ThrowServerSideExceptionButtonLocator.ClickAsync();
    await Expect(CounterStateGuidLocator).ToHaveTextAsync(initialGuid!);
  }
}
