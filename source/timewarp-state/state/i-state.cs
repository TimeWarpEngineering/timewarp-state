#region Purpose
// Contracts every state implements: the ClientPipeline Sender, Guid, Initialize and CancelOperations.
#endregion

#region Design
// Split in two so non-generic code (Store, behaviors) can work with IState while IState<TState> carries the
// self type. IState<TState> is covariant.

// The store pipeline sender. Components and pipeline behaviors dispatch actions through
// the same ClientPipeline the store uses. Action handlers must not send
// actions; they publish notifications instead (TWS0002).
// string? CacheKey { get; }
// DateTime? TimeStamp { get; }
// TimeSpan CacheDuration { get; }
// bool IsCacheValid(string currentCacheKey);
#endregion

namespace TimeWarp.State;

public interface IState
{
  ISender<ClientPipeline> Sender { get; set; }
  Guid Guid { get; }

  void Initialize();
  public void CancelOperations();
}

public interface IState<out TState> : IState;
