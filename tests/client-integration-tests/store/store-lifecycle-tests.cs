#region Purpose
// Integration tests for Store lifecycle: GetState, Reset, RemoveState and PreviousState.
#endregion

#region Design
// Uses the test app's CounterState and BlueState in the scoped store from BaseTest. A new instance is detected by a
// new Guid. ReturnNull_WhenStateNeverExisted uses EventStreamState because scopes and test order mean other states may
// already have a PreviousState.

// Act
// Assert
// Act - GetState triggers initialization
// Assert - CounterState.Initialize() sets Count to 3
// Arrange
// Assert - new instance with different Guid
// Arrange/Act - get previous state for a state type that was never accessed
// Using a state that no other test uses to ensure clean state
// Note: Due to test execution order and shared scopes, previously accessed states
// may have PreviousState set even after RemoveState/Reset
// Act - get previous state for EventStreamState which is not used by other tests
// Assert - should be null since this state was never accessed in this scope
// Act - send action to modify state
#endregion

namespace StoreLifecycle;

public class GetState_Should : BaseTest
{
  public GetState_Should(ClientHost clientHost) : base(clientHost) { }

  public void ReturnSameStateInstance_OnRepeatedCalls()
  {
    CounterState counterState = Store.GetState<CounterState>();
    CounterState secondCounterState = Store.GetState<CounterState>();

    counterState.ShouldBeSameAs(secondCounterState);
  }

  public void ReturnDifferentInstances_ForDifferentStateTypes()
  {
    CounterState counterState = Store.GetState<CounterState>();
    BlueState blueState = Store.GetState<BlueState>();

    counterState.ShouldNotBeNull();
    blueState.ShouldNotBeNull();
    counterState.ShouldNotBeSameAs(blueState);
  }

  public void InitializeState_OnFirstAccess()
  {
    CounterState counterState = Store.GetState<CounterState>();

    counterState.Count.ShouldBe(3);
    counterState.Guid.ShouldNotBe(Guid.Empty);
  }
}

public class Reset_Should : BaseTest
{
  public Reset_Should(ClientHost clientHost) : base(clientHost) { }

  public void CreateNewInstance_AfterReset()
  {
    CounterState counterState = Store.GetState<CounterState>();
    Guid originalGuid = counterState.Guid;

    Store.Reset();
    CounterState newStateCounterState = Store.GetState<CounterState>();

    newStateCounterState.ShouldNotBeSameAs(counterState);
    newStateCounterState.Guid.ShouldNotBe(originalGuid);
  }
}

public class RemoveState_Should : BaseTest
{
  public RemoveState_Should(ClientHost clientHost) : base(clientHost) { }

  public void CreateNewInstance_AfterRemoveState()
  {
    BlueState blueState = Store.GetState<BlueState>();
    Guid originalGuid = blueState.Guid;

    Store.RemoveState<BlueState>();
    BlueState newStateBlueState = Store.GetState<BlueState>();

    newStateBlueState.ShouldNotBeSameAs(blueState);
    newStateBlueState.Guid.ShouldNotBe(originalGuid);
  }
}

public class PreviousState_Should : BaseTest
{
  public PreviousState_Should(ClientHost clientHost) : base(clientHost) { }

  public void ReturnNull_WhenStateNeverExisted()
  {
    
    var eventStreamState = Store.GetPreviousState<Test.App.Client.Features.EventStream.EventStreamState>();

    eventStreamState.ShouldBeNull();
  }

  public async Task TrackPreviousState_AfterAction()
  {
    Store.RemoveState<BlueState>();
    BlueState blueState = Store.GetState<BlueState>();
    int initialCount = blueState.Count;
    Guid initialGuid = blueState.Guid;

    await Send(new BlueState.IncrementCountActionSet.Action { Amount = 5 });

    BlueState? previousStateBlueState = Store.GetPreviousState<BlueState>();
    previousStateBlueState.ShouldNotBeNull();
    previousStateBlueState.Count.ShouldBe(initialCount);
    previousStateBlueState.Guid.ShouldBe(initialGuid);
  }

  public async Task HaveNewGuid_AfterAction()
  {
    Store.RemoveState<CounterState>();
    CounterState counterState = Store.GetState<CounterState>();
    Guid initialGuid = counterState.Guid;

    await Send(new CounterState.IncrementCountActionSet.Action { Amount = 1 });

    CounterState currentStateCounterState = Store.GetState<CounterState>();
    currentStateCounterState.Guid.ShouldNotBe(initialGuid);
  }
}
