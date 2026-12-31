#region Purpose
// Provide component-owned selectors over each observed state in a scoped store.
#endregion

#region Design
// Create selectors in Component.Build so the reactive owner disposes them on
// unmount. Only the backing signals belong to the DI scope. Touch also refreshes
// selectors when overlapping actions write to the same live clone.
#endregion

namespace TimeWarp.State.NetWasm;

public sealed class StateSignals(IStore store) : IDisposable
{
  private readonly Dictionary<Type, object> Signals = [];
  private event Action? Refresh;
  private bool Disposed;

  public Computed<TValue> Select<TState, TValue>(Func<TState, TValue> selector) where TState : class, IState
  {
    ObjectDisposedException.ThrowIf(Disposed, this);
    ArgumentNullException.ThrowIfNull(selector);
    if (!Signals.TryGetValue(typeof(TState), out object? existing))
    {
      Signal<TState> stateSignal = new(store.GetState<TState>(), ReferenceEqualityComparer.Instance);
      Signals.Add(typeof(TState), stateSignal);
      Refresh += () =>
      {
        if (store.FindState(typeof(TState)) is not TState current) return;
        if (ReferenceEquals(stateSignal.Peek(), current)) stateSignal.Touch();
        else stateSignal.Value = current;
      };
      existing = stateSignal;
    }
    Signal<TState> signal = (Signal<TState>)existing;
    return new Computed<TValue>(() => selector(signal.Value));
  }

  internal void Reconcile() => Scheduler.Batch(() => Refresh?.Invoke());

  public void Dispose()
  {
    Disposed = true;
    Refresh = null;
    Signals.Clear();
  }
}
