#region Purpose
// Cover the test app's server persistence and the individual client examples.
#endregion

#region Design
// Each test starts with an isolated browser context. Wait for interactivity before clicking prerendered controls.
#endregion

namespace ClientPageTests;

[TestClass]
public class ClientPageTests : PageTest
{
  private async Task OpenServerPage(string route)
  {
    await Page.GotoAsync(Configuration.GetSutBaseUrl() + route);
    await PageUtilities.ValidateRenderModesAsync(this, Page, RenderModes.Server);
  }

  [TestMethod]
  public async Task ServerSidePersistenceSurvivesReloadAndSeparatesTabs()
  {
    string url = Configuration.GetSutBaseUrl() + "/ServerSidePersistenceTestPage";
    await OpenServerPage("/ServerSidePersistenceTestPage");
    await Page.Locator("[data-qa=increment-purple-count]").ClickAsync();
    await Expect(Page.Locator("[data-qa=purple-state-count]")).ToHaveTextAsync("6");
    await Page.Locator("[data-qa=increment-blue-count]").ClickAsync();
    await Expect(Page.Locator("[data-qa=blue-state-count]")).ToHaveTextAsync("5");
    string purple = await Page.Locator("[data-qa=purple-state-guid]").InnerTextAsync();
    string blue = await Page.Locator("[data-qa=blue-state-guid]").InnerTextAsync();

    await Page.WaitForFunctionAsync
    (
      """
      ([purple, blue]) =>
        JSON.parse(localStorage.getItem("Test.App.Client.Features.Purple.PurpleState"))?.guid === purple &&
        JSON.parse(sessionStorage.getItem("Test.App.Client.Features.Blue.BlueState"))?.guid === blue
      """,
      new[] { purple, blue }
    );
    await Page.ReloadAsync();
    await PageUtilities.ValidateRenderModesAsync(this, Page, RenderModes.Server);
    await Expect(Page.Locator("[data-qa=purple-state-count]")).ToHaveTextAsync("6");
    await Expect(Page.Locator("[data-qa=blue-state-count]")).ToHaveTextAsync("5");
    await Expect(Page.Locator("[data-qa=purple-state-guid]")).ToHaveTextAsync(purple);
    await Expect(Page.Locator("[data-qa=blue-state-guid]")).ToHaveTextAsync(blue);

    IPage newPage = await Context.NewPageAsync();
    await newPage.GotoAsync(url);
    await Expect(newPage.Locator("[data-qa=purple-state-guid]")).ToHaveTextAsync(purple);
    await Expect(newPage.Locator("[data-qa=blue-state-count]")).ToHaveTextAsync("2");
    await Expect(newPage.Locator("[data-qa=blue-state-guid]")).Not.ToHaveTextAsync(blue);
  }

  [TestMethod]
  public async Task ActiveActionsTrackTheRunningTask()
  {
    await OpenServerPage("/ActiveActionsPage");
    await Page.Locator("[data-qa=TwoSecondButton]").ClickAsync();
    ILocator activeLocator = Page.Locator("p").Filter(new() { HasText = "ActionTrackingState.IsActive:" });
    await Expect(activeLocator).ToContainTextAsync("True");
    await Expect(activeLocator).ToContainTextAsync("False", new() { Timeout = 10000 });
  }

  [TestMethod]
  public async Task CustomInputBindsTheAmount()
  {
    await OpenServerPage("/customInput");
    ILocator amountLocator = Page.GetByLabel("Amount");
    await amountLocator.FillAsync("27");
    await amountLocator.BlurAsync();
    await Expect(Page.GetByText("Amount: 27", new() { Exact = true })).ToBeVisibleAsync();
  }

  [TestMethod]
  public async Task CloneableActionUsesTheCustomClone()
  {
    await OpenServerPage("/iclonable-test");
    await Page.Locator("[data-qa=TestButton]").ClickAsync();
    await Expect(Page.GetByText("CloneableState.Count: 43", new() { Exact = true })).ToBeVisibleAsync();
  }

  [TestMethod]
  public async Task WasmWeatherFetchesRows()
  {
    await Page.GotoAsync(Configuration.GetSutBaseUrl() + "/WasmWeatherForecastsPage");
    await Expect(Page.Locator("[data-qa=WeatherForecastTable] tbody tr").First).ToBeVisibleAsync(new() { Timeout = 30000 });
    await PageUtilities.ValidateRenderModesAsync(this, Page, RenderModes.Wasm);
  }

  [TestMethod]
  public async Task ServicesListsTheStore()
  {
    await Page.GotoAsync(Configuration.GetSutBaseUrl() + "/services");
    await Expect(Page.Locator(".card-title").Filter(new() { HasText = "TimeWarp.State.IStore" }).First).ToBeVisibleAsync();
  }
}
