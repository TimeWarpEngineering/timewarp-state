#region Purpose
// Base component for test-app pages, exposing each test state through GetState<T>.
#endregion

#region Design
// Builds the @RenderModeDisplay fragment the E2E tests read, on top of TimeWarpStateComponent. Every property
// subscribes the component to that state's changes, except NoSubRouteState, which uses placeSubscription: false.
#endregion

namespace Test.App.Client.Features.Base.Components;

public abstract class BaseComponent : TimeWarpStateComponent
{
  protected readonly RenderFragment RenderModeDisplayRenderFragment;

  protected string RenderModeDisplayString => $"RendererInfo.Name: {RendererInfo.Name}\nAssignedRenderMode: {AssignedRenderMode?.GetType().Name ?? "None"}\nRendererInfo.IsInteractive: {RendererInfo.IsInteractive}";

  protected BaseComponent()
  {
    RenderModeDisplayRenderFragment = renderTreeBuilder =>
    {
      renderTreeBuilder.OpenComponent<TimeWarp.Features.Developer.RenderModeDisplay>(0);
      renderTreeBuilder.AddComponentParameter(1, nameof(TimeWarp.Features.Developer.RenderModeDisplay.RendererInfoName), RendererInfo.Name);
      renderTreeBuilder.AddComponentParameter(2, nameof(TimeWarp.Features.Developer.RenderModeDisplay.AssignedRenderModeName), AssignedRenderMode?.GetType().Name ?? "None");
      renderTreeBuilder.AddComponentParameter(3, nameof(TimeWarp.Features.Developer.RenderModeDisplay.RendererInfoIsInteractive), RendererInfo.IsInteractive);
      renderTreeBuilder.CloseComponent();
    };
  }

  protected ApplicationState ApplicationState => GetState<ApplicationState>();
  internal BlueState BlueState => GetState<BlueState>();
  internal CounterState CounterState => GetState<CounterState>();
  internal CloneableState CloneableState => GetState<CloneableState>();
  internal EventStreamState EventStreamState => GetState<EventStreamState>();
  internal PurpleState PurpleState => GetState<PurpleState>();
  internal ActionTrackingState ActionTrackingState => GetState<ActionTrackingState>();
  internal RouteState RouteState => GetState<RouteState>();
  internal RouteState NoSubRouteState => GetState<RouteState>(placeSubscription: false);
  internal ThemeState ThemeState => GetState<ThemeState>();
  internal WeatherForecastsState WeatherForecastsState => GetState<WeatherForecastsState>();
  internal CacheableWeatherState CacheableWeatherState => GetState<CacheableWeatherState>();

  // ReSharper disable once UnusedMember.Global - Can be used by inheriting classes not in this library.
  protected Task Send(IRequest request) => Sender.Send(request).AsTask();
}
