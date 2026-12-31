#region Purpose
// Provide component-owned selectors over each observed state in a scoped store.
#endregion

#region Design
// Create selectors in Component.Build so the reactive owner disposes them on
// unmount. Only the backing signals belong to the DI scope. Touch also refreshes
// selectors when overlapping actions write to the same live clone.
// Synchronous binding failures must preserve the handler result, exception or cancellation.
#endregion

namespace TimeWarp.State.NetWasm;

public sealed partial class StateSignals(IStore store, ILogger<StateSignals>? logger = null) : IDisposable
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
        TState current = store.GetState<TState>();
        if (ReferenceEquals(stateSignal.Peek(), current)) stateSignal.Touch();
        else stateSignal.Value = current;
      };
      existing = stateSignal;
    }
    Signal<TState> signal = (Signal<TState>)existing;
    return new Computed<TValue>(() => selector(signal.Value));
  }

  internal void Reconcile()
  {
    try
    {
      Scheduler.Batch(() => Refresh?.Invoke());
    }
    catch (Exception exception)
    {
      if (logger is null) ReportBindingFailure(exception.ToString());
      else logger.LogError(exception, "Failed to refresh NetWasm state bindings");
    }
  }

  [System.Runtime.InteropServices.JavaScript.JSImport("globalThis.console.error")]
  private static partial void ReportBindingFailure(string message);

  public void Dispose()
  {
    Disposed = true;
    Refresh = null;
    Signals.Clear();
  }
}
