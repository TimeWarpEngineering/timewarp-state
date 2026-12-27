#region Purpose
// Optional Blazor base component that injects the Store, Subscriptions and the ClientPipeline Sender, subscribes on
// GetState and decides whether to render.
#endregion

#region Design
// Partial class split by concern across timewarp-state-component.*.cs. Id is the type name plus a static per-name
// instance count. ShouldRender consumes one pending reason. Blazor's own requests default to Event.
// Parameter comparison can veto only an unmarked request during the synchronous parameter pass.
// Dispose removes subscriptions and cancels the component's CancellationTokenSource.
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
  
  private RenderReasonCategory PendingRenderReasonCategory;
  private bool VetoParameterRender;

  protected override bool ShouldRender()
  {
    if (TimeWarpStateOptions is { CaptureRenderCaller: true })
    {
      ShouldRenderWasCalledBy = FormatRenderCaller(new StackTrace().GetFrame(1));
    }

    RenderReasonCategory renderReasonCategory = PendingRenderReasonCategory;
    PendingRenderReasonCategory = RenderReasonCategory.None;
    bool shouldRender = renderReasonCategory != RenderReasonCategory.None || !VetoParameterRender;
    if (shouldRender)
    {
      RenderReason = renderReasonCategory == RenderReasonCategory.None ? RenderReasonCategory.Event : renderReasonCategory;
      if (renderReasonCategory is not (RenderReasonCategory.ParameterChanged or RenderReasonCategory.UntrackedParameter))
      {
        RenderReasonDetail = null;
      }
    }

    Logger.LogTrace
    (
      EventIds.TimeWarpStateComponent_ShouldRenderEventId,
      "{ComponentId}: ShouldRender triggered: {RenderDetails}",
      Id,
      new { RenderReason, RenderReasonDetail, ShouldRender = shouldRender }
    );

    return shouldRender;
  }
}
