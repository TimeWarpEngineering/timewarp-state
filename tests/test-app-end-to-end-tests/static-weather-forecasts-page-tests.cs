#region Purpose
// E2E test: the statically rendered weather page shows a header row plus 5 forecasts.
#endregion

#region Design
// Static render mode only. The page builds five forecasts in OnInitializedAsync. The weather API takes Days separately.

// Navigate to the Weather Forecasts page
// Define the locators for the render modes and weather table
// Validate render modes
// Validate weather table
// Check that the weather table is visible
// Validate the content of the weather table
// 1 header row + 5 data rows
#endregion

namespace StaticWeatherForecastsPageTests;

[TestClass]
public class WeatherForecastsTests : PageTest
{
  private string SutBaseUrl = null!;
  private ILocator WeatherTableLocator = null!;

  [TestInitialize]
  public async Task Initialize()
  {
    SutBaseUrl = Configuration.GetSutBaseUrl() ?? throw new InvalidOperationException("SUT base URL is not configured.");

    await Page.GotoAsync($"{SutBaseUrl}/StaticWeatherForecastsPage");

    WeatherTableLocator = Page.Locator("[data-qa='weather-table']");
  }

  [TestMethod]
  public async Task TestWeatherForecasts()
  {
    await PageUtilities.ValidateRenderModesAsync(this, Page, RenderModes.Static, ConfiguredRenderModes.None);

    await ValidateWeatherTable();
  }

  private async Task ValidateWeatherTable()
  {
    await Expect(WeatherTableLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 5000 });

    ILocator locator = WeatherTableLocator.Locator("tr");
    await Expect(locator).ToHaveCountAsync(6);
    
  }
}
