#region Purpose
// Optional Blazor base component that injects the Store, Subscriptions and the ClientPipeline Sender, subscribes on
// GetState and decides whether to render.
#endregion

#region Design
// Partial class split by concern across timewarp-state-component.*.cs. Id is the type name plus a static per-name
// instance count. ShouldRender classifies the render reason from flags set during the cycle, then resets them;
// Dispose removes subscriptions and cancels the component's CancellationTokenSource.
// The component is an optional base class: it injects the Store, Subscriptions and the pipeline Sender, implements
// ITimeWarpStateComponent, and exposes ReRender so custom logic can request a StateHasChanged.
// ShouldRender sets RenderReason in this order:
// 1. Event: none of ShouldReRender, SetParametersAsync, or ReRender ran, so an event handler most likely called
//    Blazor's StateHasChanged directly.
// 2. ParameterChanged: SetParametersAsync ran with a change from the parent and set ParameterTriggered.
// 3. Subscription: a subscribed state changed and set SubscriptionTriggered.
// 4. Forced: an explicit re-render request set ForceRender.
// 5. StateHasChanged: ReRender ran, usually from custom logic.
// The flags are reset after each render cycle.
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
      RenderReason = RenderReasonCategory.Event;
      shouldRender = true;
    }
    else if (ParameterTriggered)
    {
      RenderReason = RenderReasonCategory.ParameterChanged;
      shouldRender = true;
    }
    else if (SubscriptionTriggered)
    {
      RenderReason = RenderReasonCategory.Subscription;
      shouldRender = true;
    }
    else if (ReRenderWasCalled)
    {
      RenderReason = RenderReasonCategory.Forced;
      shouldRender = true;
    }
    else if (StateHasChangedWasCalled)
    {
      RenderReason = RenderReasonCategory.StateHasChanged;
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
        RenderReason,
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
