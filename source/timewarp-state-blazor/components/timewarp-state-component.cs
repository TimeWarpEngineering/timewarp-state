#region Purpose
// Optional Blazor base component that injects the Store, Subscriptions and the ClientPipeline Sender, subscribes on
// GetState and decides whether to render.
#endregion

#region Design
// Partial class split by concern across timewarp-state-component.*.cs. Id is the type name plus a static per-name
// instance count. ShouldRender classifies the render reason from flags set during the cycle, then resets them;
// Dispose removes subscriptions and cancels the component's CancellationTokenSource.

// A non required Base Class that injects the store pipeline Sender and Store.
// And exposes StateHasChanged
// Implements ITimeWarpStateComponent by Injecting
// Cancel and dispose the CancellationTokenSource
// Determine render trigger:
// 1. Event: If neither ShouldReRender, SetParametersAsync, nor ReRender (StateHasChanged) was called,
// it's likely an event-triggered render that directly called Blazor's StateHasChanged.
// 2. Parameter change: Detected when SetParametersAsync was called, setting ParameterTriggered.
// 3. Subscription update: When a subscribed state changes, setting SubscriptionTriggered.
// 4. Forced render: Explicit request to re-render, setting ForceRender.
// 5. Manual StateHasChanged: Detected when ReRender was called, typically from custom logic.
// Came from Parent
// Came from State Subscription
// Could have been called from custom logic
// Reset flags for next render cycle
#endregion

namespace TimeWarp.State;

public partial class TimeWarpStateComponent : ComponentBase, IDisposable, ITimeWarpStateComponent
{
  [Inject] private IStore Store { get; set; } = null!;
  [Inject] private IServiceProvider ServiceProvider { get; set; } = null!;
  [Inject] private ILogger<TimeWarpStateComponent> Logger { get; set; } = null!;

  [Inject] private Subscriptions Subscriptions { get; set; } = null!;
  [Inject] protected ISender<ClientPipeline> Sender { get; set; } = null!;

  protected CancellationTokenSource CancellationTokenSource { get; } = new();
  protected CancellationToken CancellationToken => CancellationTokenSource.Token;
  
  private static readonly ConcurrentDictionary<string, int> InstanceCounts = new();
  private bool Constructed;

  public string Id { get; }

  [Parameter] public string? TestId { get; set; }

  public TimeWarpStateComponent()
  {
    string name = GetType().Name;
    int count = InstanceCounts.AddOrUpdate(name, 1, updateValueFactory: (_, value) => value + 1);
    Id = $"{name}-{count}";
    Constructed = true;
  }

  public virtual void Dispose()
  {
    Logger.LogDebug
    (
      EventIds.TimeWarpStateComponent_DisposingEventId
      ,"{ComponentId}: Disposing {Details}"
      ,Id
      ,new
      {
        RenderCount
      }
    );
    Subscriptions.Remove(this);

    if (!CancellationTokenSource.IsCancellationRequested)
    {
      CancellationTokenSource.Cancel();
    }

    CancellationTokenSource.Dispose();

    GC.SuppressFinalize(this);
  }

  protected TState GetState<TState>(bool placeSubscription = true) where TState : IState
  {
    Type stateType = typeof(TState);
    if (placeSubscription) Subscriptions.Add(stateType, this);
    StateRenderKindObserver.Observe(ServiceProvider, () => RendererInfo.IsInteractive);
    return Store.GetState<TState>();
  }

  protected void RemoveState<TState>() where TState : IState
  {
    Store.RemoveState<TState>();
  }
  
  protected override bool ShouldRender()
  {
    if (TimeWarpStateOptions is { CaptureRenderCaller: true })
    {
      ShouldRenderWasCalledBy = FormatRenderCaller(new StackTrace().GetFrame(1));
    }

    
    bool shouldRender = false;

    bool eventTriggered =
      !SetParametersAsyncWasCalled &&
      !ShouldReRenderWasCalled &&
      !ReRenderWasCalled;

    if (eventTriggered)
    {
      RenderReasonRenderReasonCategory = RenderReasonCategory.Event;
      shouldRender = true;
    }
    else if (ParameterTriggered)
    {
      RenderReasonRenderReasonCategory = RenderReasonCategory.ParameterChanged;
      shouldRender = true;
    }
    else if (SubscriptionTriggered)
    {
      RenderReasonRenderReasonCategory = RenderReasonCategory.Subscription;
      shouldRender = true;
    }
    else if (ReRenderWasCalled)
    {
      RenderReasonRenderReasonCategory = RenderReasonCategory.Forced;
      shouldRender = true;
    }
    else if (StateHasChangedWasCalled)
    {
      RenderReasonRenderReasonCategory = RenderReasonCategory.StateHasChanged;
      shouldRender = true;
    }

    Logger.LogTrace
    (
      EventIds.TimeWarpStateComponent_ShouldRenderEventId,
      "{ComponentId}: ShouldRender triggered: {RenderDetails}",
      Id,
      new
      {
        EventTriggered = eventTriggered,
        SetParametersAsyncWasCalled,
        ShouldReRenderWasCalled,
        ReRenderWasCalled,
        ParameterTriggered,
        SubscriptionTriggered,
        StateHasChangedWasCalled,
        RenderReasonRenderReasonCategory,
        RenderReasonDetail,
        ShouldRender = shouldRender
      }
    );
    
    ShouldReRenderWasCalled = false;
    SetParametersAsyncWasCalled = false;
    ReRenderWasCalled = false;
    ParameterTriggered = false;
    SubscriptionTriggered = false;

    return shouldRender;
  }
}
