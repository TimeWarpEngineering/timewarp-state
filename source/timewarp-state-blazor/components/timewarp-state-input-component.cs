#region Purpose
// Optional base for Blazor input components (InputBase<TValue>) that subscribe to TimeWarp.State, plus the
// InstanceCounter used to build their Ids.
#endregion

#region Design
// Mirrors TimeWarpStateComponent's injection and GetState subscription, but derives from InputBase so form binding
// and validation keep working. Ids come from a static counter keyed by TValue.

// A non required Base Class that injects the store pipeline Sender and Store.
// And exposes StateHasChanged
// Implements ITimeWarpStateComponent by Injecting
#endregion

namespace TimeWarp.State;

public abstract class TimeWarpStateInputComponent<TValue> : InputBase<TValue>, IDisposable, ITimeWarpStateComponent
{
  protected TimeWarpStateInputComponent()
  {
    string name = GetType().Name;
    InstanceCounter.IncrementCount<TValue>();
    int count = InstanceCounter.GetCount<TValue>();
    Id = $"{name}-{count}";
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
    StateRenderKindObserver.Observe(ServiceProvider, () => RendererInfo.IsInteractive);
    return Store.GetState<TState>();
  }

  public void Dispose()
  {
    Subscriptions.Remove(this);
    GC.SuppressFinalize(this);
  }
}

public static class InstanceCounter
{
  private static readonly ConcurrentDictionary<Type, int> InstanceCounts = new();

  public static int GetCount<T>() => InstanceCounts.GetOrAdd(typeof(T), 0);

  public static void IncrementCount<T>() => InstanceCounts.AddOrUpdate(typeof(T), 1, (_, count) => count + 1);
}
