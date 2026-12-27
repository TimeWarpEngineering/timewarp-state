#region Purpose
// TimeWarpStateComponent's subscription re-render logic: ReRender, the StateHasChanged wrapper, ShouldReRender and
// render-trigger registration.
#endregion

#region Design
// Scope the request to base.StateHasChanged because the first render and coalesced requests bypass ShouldRender.
// Render triggers are per-state-type predicates kept in a ConcurrentDictionary and evaluated against the previous
// state from the Store. A state with no registered trigger always re-renders. RegisterRenderTrigger compiles a
// property selector and compares previous and current values with Equals.
// Example: RegisterRenderTrigger<CounterState>(state => state.Count);

// Subscriptions calls ReRender immediately after a successful check. Carry that reason onto the dispatcher.
// ComponentBase calls its own non-virtual StateHasChanged for events. Only explicit calls use the wrapper.
#endregion

namespace TimeWarp.State;

public partial class TimeWarpStateComponent
{
  private readonly ConcurrentDictionary<Type, Func<bool>> RenderTriggers = new();

  private TState? GetPreviousState<TState>() where TState:IState => Store.GetPreviousState<TState>();

  public string? StateHasChangedWasCalledBy  { get; private set; }

  public void ReRender()
  {
    RenderReasonCategory renderReasonCategory = PendingRenderReasonCategory is RenderReasonCategory.Subscription or RenderReasonCategory.RenderTrigger
      ? PendingRenderReasonCategory
      : RenderReasonCategory.Forced;
    PendingRenderReasonCategory = RenderReasonCategory.None;
    RequestRender(renderReasonCategory);
  }

  protected new void StateHasChanged()
  {
    if (TimeWarpStateOptions is { CaptureRenderCaller: true })
    {
      StateHasChangedWasCalledBy = FormatRenderCaller(new StackTrace().GetFrame(1));
    }
    RequestRender(RenderReasonCategory.StateHasChanged);
  }

  private void RequestRender(RenderReasonCategory renderReasonCategory)
  {
    InvokeAsync(() =>
    {
      RenderReasonCategory previousRenderReasonCategory = PendingRenderReasonCategory;
      PendingRenderReasonCategory = renderReasonCategory;
      try
      {
        base.StateHasChanged();
      }
      finally
      {
        PendingRenderReasonCategory = previousRenderReasonCategory;
      }
    });
  }

  public virtual bool ShouldReRender(Type stateType)
  {
    ArgumentNullException.ThrowIfNull(stateType);

    if (!RenderTriggers.TryGetValue(stateType, out Func<bool>? check))
    {
      PendingRenderReasonCategory = RenderReasonCategory.Subscription;
      return true;
    }

    if (!check()) return false;
    PendingRenderReasonCategory = RenderReasonCategory.RenderTrigger;
    return true;
  }

  protected bool ShouldReRender<TState>(Type stateType, Func<TState, bool> condition) where TState : IState
  {
    if (stateType != typeof(TState)) return false;
    TState? previousState = GetPreviousState<TState>();
    bool result = previousState == null || condition(previousState);
    if (result) PendingRenderReasonCategory = RenderReasonCategory.RenderTrigger;
    Logger.LogDebug
    (
      EventIds.TimeWarpStateComponent_ShouldReRenderEventId
      ,"{ComponentId}: ShouldReRender {Details}"
      ,Id
      ,new
        {
          StateName = stateType.FullName
          ,Result = result
        }
    );

    return result;
  }
  
  protected void RegisterRenderTriggerCondition<TState>(Func<TState, bool> triggerCondition) where TState : IState
  {
    RenderTriggers[typeof(TState)] = () => ShouldReRender(typeof(TState), triggerCondition);
  }
  protected void RegisterRenderTrigger<TState>(Expression<Func<TState, object?>> expression) where TState : IState
  {
    ArgumentNullException.ThrowIfNull(expression);

    Func<TState, TState, bool> comparisonFunc = CreateComparisonFunc(expression);

    RenderTriggers[typeof(TState)] = () =>
    {
      TState? previousState = GetPreviousState<TState>();
      TState currentState = GetState<TState>(false);
      return previousState == null || comparisonFunc(previousState, currentState);
    };
  }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "RegisterRenderTrigger compiles a caller-supplied selector. Native AOT cannot compile expression trees; the state type is rooted by the component. Follow-up: a source-generated comparison.")]
  private static Func<TState, TState, bool> CreateComparisonFunc<TState>(Expression<Func<TState, object?>> expression) where TState : IState
  {
    Func<TState, object?> compiledSelector = expression.Compile();

    return (previous, current) =>
    {
      object? previousValue = compiledSelector(previous);
      object? currentValue = compiledSelector(current);

      return !Equals(previousValue, currentValue);
    };
  }
}
