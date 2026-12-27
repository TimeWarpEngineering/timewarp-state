#region Purpose
// CacheableWeatherState: weather forecasts held by a TimeWarpCacheableState, used to test action result caching.
#endregion

#region Design
// CacheDuration is 10 seconds so tests can observe expiry. The base class invalidates the cache
// before InitializeState clears the list.

// Set this to short duration for testing
#endregion

namespace Test.App.Client.Features.WeatherForecast;

using static Contracts.Features.WeatherForecast.GetWeatherForecasts;

public sealed partial class CacheableWeatherState: TimeWarpCacheableState<CacheableWeatherState>
{
  private Response? WeatherForecastListResponse;

  public IReadOnlyList<WeatherForecastDto>? WeatherForecasts => WeatherForecastListResponse?.AsReadOnly();

  public CacheableWeatherState()
  {
    CacheDuration = TimeSpan.FromSeconds(10);
  }
  
  protected override void InitializeState()
  {
    WeatherForecastListResponse = null;
  }
}
