#region Purpose
// Shared Playwright helpers for the E2E tests.
#endregion

#region Design
// WaitTillBlazorWasmIsDownloadedAsync polls localStorage for a blazor-resource-hash key (10 tries, 1 s apart) so a
// reload comes up in WebAssembly mode. ValidateRenderModesAsync reads the data-qa render-mode spans every test page
// shows. Enhanced navigation can update the URL while the previous page still displays the same mode.
// Home stays static. Its interactive menu signals when route tracking can observe the first click.
// WaitForDestinationAsync checks the new heading before reading that mode.

// 1 second
// Evaluate JavaScript to check for the key in local storage
#endregion

namespace Test.App.EndToEnd.Tests;

public static class PageUtilities
{
  private static ILocator CurrentRenderModeLocator(IPage page)
  {
    return page.Locator("[data-qa='current-render-mode']");
  }

  private static ILocator ConfiguredRenderModeLocator(IPage page)
  {
    return page.Locator("[data-qa='configured-render-mode']");
  }

  public static async Task WaitTillBlazorWasmIsDownloadedAsync(IPage page)
  {
    const int retries = 10;
    const int delay = 1000;

    for (int i = 0; i < retries; i++)
    {
      bool isBlazorDownloaded = await page.EvaluateAsync<bool>(@"
      () => {
        for (let i = 0; i < localStorage.length; i++) {
          if (localStorage.key(i).includes('blazor-resource-hash:')) {
            return true;
          }
        }
        return false;
      }
    ");

      if (isBlazorDownloaded)
      {
        return;
      }

      await Task.Delay(delay);
    }

    throw new Exception("Blazor WASM resource was not downloaded within the expected time.");
  }

  public static async Task WaitForSavedCountersAsync(IPage page, string purple, int purpleCount, string blue, int blueCount)
  {
    await page.WaitForFunctionAsync
    (
      """
      expected => {
        const purple = JSON.parse(localStorage.getItem("Test.App.Client.Features.Purple.PurpleState"));
        const blue = JSON.parse(sessionStorage.getItem("Test.App.Client.Features.Blue.BlueState"));
        return purple?.guid === expected.purple && purple.count === expected.purpleCount &&
          blue?.guid === expected.blue && blue.count === expected.blueCount;
      }
      """,
      new { purple, purpleCount, blue, blueCount }
    );
  }

  public static async Task WaitForJavaScriptInteropReadyAsync(IPage page)
  {
    await page.WaitForFunctionAsync
    (
      """
      () => window.TimeWarpState
        && window.TimeWarpState.jsonRequestHandler
        && typeof window.InteropTest === 'function'
      """,
      options: new PageWaitForFunctionOptions { Timeout = 10000 }
    );
  }

  public static Task WaitForInteractiveNavMenuAsync(IPage page)
  {
    return page.Locator(".container-fluid[title*='RendererInfo.IsInteractive: True']").WaitForAsync();
  }

  public static async Task WaitForDestinationAsync
  (
    PlaywrightTest playwrightTest,
    IPage page,
    string url,
    string heading,
    string expectedCurrentMode
  )
  {
    await playwrightTest.Expect(page).ToHaveURLAsync(url);
    await playwrightTest.Expect(page.GetByRole(AriaRole.Heading, new() { Name = heading, Exact = true })).ToBeVisibleAsync();
    await ValidateRenderModesAsync(playwrightTest, page, expectedCurrentMode);
  }

  public static Task ValidateRenderModesAsync(PlaywrightTest playwrightTest, IPage page, string expectedCurrentMode)
  {
    return ValidateRenderModesAsync(playwrightTest, page, expectedCurrentMode, ConfiguredRenderModes.ForCurrentRenderMode(expectedCurrentMode));
  }

  public static async Task ValidateRenderModesAsync(PlaywrightTest playwrightTest, IPage page, string expectedCurrentMode, string expectedConfiguredMode)
  {
    ILocator currentRenderModeLocator = page.Locator("[data-qa='current-render-mode']");
    ILocator configuredRenderModeLocator = page.Locator("[data-qa='configured-render-mode']");

    await playwrightTest.Expect(currentRenderModeLocator).ToHaveTextAsync(expectedCurrentMode, new() { Timeout = 10000 });
    await playwrightTest.Expect(configuredRenderModeLocator).ToHaveTextAsync(expectedConfiguredMode);
  }
}
