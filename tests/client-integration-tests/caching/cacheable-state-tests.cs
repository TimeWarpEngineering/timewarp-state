#region Purpose
// Integration tests for TimeWarpCacheableState, using the test app's CacheableWeatherState.
#endregion

#region Design
// Each test calls Store.RemoveState first for a fresh state, then sends the real fetch action through the pipeline to
// the in-process test server. A repeat fetch inside CacheDuration must keep the same CacheKey and TimeStamp.

// Arrange - ensure fresh state
// Act
// Assert
// Arrange
// Assert - cache key should be set based on action type
// Assert - timestamp should be set to approximately now
// First fetch to populate cache
// Act - fetch again (should use cache)
// Assert - cache key and timestamp should remain the same (cache was used)
#endregion

namespace CacheableStateTests;

public class CacheableState_Should : BaseTest
{
  public CacheableState_Should(ClientHost clientHost) : base(clientHost) { }

  private CacheableWeatherState CacheableWeatherState => Store.GetState<CacheableWeatherState>();

  public void HaveNullCacheKey_Initially()
  {
    Store.RemoveState<CacheableWeatherState>();

    CacheableWeatherState cacheableWeatherState = Store.GetState<CacheableWeatherState>();

    cacheableWeatherState.CacheKey.ShouldBeNull();
    cacheableWeatherState.TimeStamp.ShouldBeNull();
  }

  public async Task SetCacheKey_AfterFetch()
  {
    Store.RemoveState<CacheableWeatherState>();
    CacheableWeatherState.CacheKey.ShouldBeNull();

    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());

    CacheableWeatherState.CacheKey.ShouldNotBeNull();
    CacheableWeatherState.CacheKey.ShouldContain("FetchWeatherForecastsActionSet");
  }

  public async Task SetTimestamp_AfterFetch()
  {
    Store.RemoveState<CacheableWeatherState>();
    DateTime beforeFetch = DateTime.UtcNow;

    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());

    CacheableWeatherState.TimeStamp.ShouldNotBeNull();
    CacheableWeatherState.TimeStamp!.Value.ShouldBeGreaterThanOrEqualTo(beforeFetch);
    CacheableWeatherState.TimeStamp!.Value.ShouldBeLessThanOrEqualTo(DateTime.UtcNow);
  }

  public async Task Reload_After_Initialize_Clears_Fresh_Data()
  {
    Store.RemoveState<CacheableWeatherState>();
    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());
    CacheableWeatherState cacheableWeatherState = CacheableWeatherState;
    cacheableWeatherState.CacheKey.ShouldNotBeNull();
    cacheableWeatherState.WeatherForecasts.ShouldNotBeNull();

    cacheableWeatherState.Initialize();

    cacheableWeatherState.CacheKey.ShouldBeNull();
    cacheableWeatherState.TimeStamp.ShouldBeNull();
    cacheableWeatherState.WeatherForecasts.ShouldBeNull();
    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());
    CacheableWeatherState.WeatherForecasts.ShouldNotBeNull();
  }

  public async Task ReturnCachedData_WhenCacheValid()
  {
    Store.RemoveState<CacheableWeatherState>();
    
    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());
    
    string? firstCacheKey = CacheableWeatherState.CacheKey;
    DateTime? firstTimestamp = CacheableWeatherState.TimeStamp;
    var firstForecasts = CacheableWeatherState.WeatherForecasts;
    
    firstCacheKey.ShouldNotBeNull();
    firstTimestamp.ShouldNotBeNull();
    firstForecasts.ShouldNotBeNull();

    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());

    CacheableWeatherState.CacheKey.ShouldBe(firstCacheKey);
    CacheableWeatherState.TimeStamp.ShouldBe(firstTimestamp);
  }

  public async Task Return_Ten_Forecasts_When_The_Action_Asks_For_Ten_Days()
  {
    Store.RemoveState<CacheableWeatherState>();

    await Send(new CacheableWeatherState.FetchWeatherForecastsActionSet.Action());

    CacheableWeatherState.WeatherForecasts.ShouldNotBeNull();
    CacheableWeatherState.WeatherForecasts.Count.ShouldBe(10);
  }
}
