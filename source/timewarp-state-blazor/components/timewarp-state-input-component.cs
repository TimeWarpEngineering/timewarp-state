#region Purpose
// Optional base for Blazor inputs that subscribe to TimeWarp.State.
#endregion

#region Design
// Share subscription ids with TimeWarpStateComponent. InputBase owns form validation and IDisposable.
#endregion

namespace TimeWarp.State;

public abstract class TimeWarpStateInputComponent<TValue> : InputBase<TValue>, ITimeWarpStateComponent
{
  protected TimeWarpStateInputComponent()
  {
    Id = ComponentId.Next(GetType().Name);
  }

  public string Id { get; }

  [Parameter] public string? TestId { get; set; }

  [Inject] public ISender<ClientPipeline> Sender { get; set; } = null!;
  [Inject] public IStore Store { get; set; } = null!;
  [Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

  [Inject] public Subscriptions Subscriptions { get; set; } = null!;

  public void ReRender() => base.InvokeAsync(StateHasChanged);

  public override Task SetParametersAsync(ParameterView parameters)
  {
    StateRenderKindObserver.Observe(ServiceProvider, () => RendererInfo.IsInteractive);
    return base.SetParametersAsync(parameters);
  }

  protected TState GetState<TState>() where TState : IState
  {
    Type stateType = typeof(TState);
    Subscriptions.Add(stateType, this);
    return Store.GetState<TState>();
  }

  protected override void Dispose(bool disposing)
  {
    if (disposing) Subscriptions.Remove(this);
    base.Dispose(disposing);
  }
}
