#region Purpose
// Integration tests for StateTransactionBehavior: clone before the handler, keep changes on success, roll back and
// publish ExceptionNotification on failure.
#endregion

#region Design
// Uses the test app's IncrementCount and ThrowException actions through the real pipeline. A rollback is detected by
// the Guid staying the same; the notification is detected through ApplicationState.ExceptionMessage, which the test
// app's handler sets.

// Integration tests for StateTransactionBehavior.
// Verifies cloning, rollback on exception, and exception notification publishing.
// Tests run through real mediator pipeline.
// Arrange
// Act - send action that modifies state
// Assert - state should have new Guid (was cloned)
// Should be 3 from Initialize()
// Act
// Assert - changes should be preserved
// First, increment to prove state changes work
// Act - send action that throws exception
// Assert - state should be rolled back to state before the throwing action
// Should still have the increment
// Should be same Guid as before exception
// Initially null
// Assert - ApplicationState should have captured the exception message
// (via ExceptionNotificationHandler)
// Act - first throw an exception
// Then send a successful action
// Assert - state should reflect the successful action
#endregion

namespace StateTransactionTests;

using Counter = Test.App.Client.Features.Counter;

public class StateTransaction_Should : BaseTest
{
  public StateTransaction_Should(ClientHost clientHost) : base(clientHost) { }

  public async Task CloneState_BeforeHandlerExecutes()
  {
    Store.RemoveState<Counter.CounterState>();
    Counter.CounterState counterState = Store.GetState<Counter.CounterState>();
    Guid initialGuid = counterState.Guid;

    await Send(new Counter.CounterState.IncrementCountActionSet.Action { Amount = 5 });

    Counter.CounterState currentStateCounterState = Store.GetState<Counter.CounterState>();
    currentStateCounterState.Guid.ShouldNotBe(initialGuid);
  }

  public async Task PreserveChanges_OnSuccessfulAction()
  {
    Store.RemoveState<Counter.CounterState>();
    Counter.CounterState counterState = Store.GetState<Counter.CounterState>();
    int initialCount = counterState.Count;

    await Send(new Counter.CounterState.IncrementCountActionSet.Action { Amount = 7 });

    Counter.CounterState currentStateCounterState = Store.GetState<Counter.CounterState>();
    currentStateCounterState.Count.ShouldBe(initialCount + 7);
  }

  public async Task RollbackState_OnException()
  {
    Store.RemoveState<Counter.CounterState>();
    Counter.CounterState counterState = Store.GetState<Counter.CounterState>();
    int initialCount = counterState.Count;
    Guid initialGuid = counterState.Guid;

    await Send(new Counter.CounterState.IncrementCountActionSet.Action { Amount = 10 });
    Counter.CounterState stateAfterIncrementCounterState = Store.GetState<Counter.CounterState>();
    stateAfterIncrementCounterState.Count.ShouldBe(initialCount + 10);
    Guid guidAfterIncrement = stateAfterIncrementCounterState.Guid;

    await Send(new Counter.CounterState.ThrowExceptionActionSet.Action("Test exception for rollback"));

    Counter.CounterState currentStateCounterState = Store.GetState<Counter.CounterState>();
    currentStateCounterState.Count.ShouldBe(initialCount + 10);
    currentStateCounterState.Guid.ShouldBe(guidAfterIncrement);
  }

  public async Task PublishExceptionNotification_OnException()
  {
    Store.RemoveState<ApplicationState>();
    ApplicationState applicationState = Store.GetState<ApplicationState>();
    applicationState.ExceptionMessage.ShouldBeNull();

    const string exceptionMessage = "Test exception message for notification";

    await Send(new Counter.CounterState.ThrowExceptionActionSet.Action(exceptionMessage));

    ApplicationState updatedApplicationState = Store.GetState<ApplicationState>();
    updatedApplicationState.ExceptionMessage.ShouldBe(exceptionMessage);
  }

  public async Task ContinueWorking_AfterException()
  {
    Store.RemoveState<Counter.CounterState>();
    Counter.CounterState counterState = Store.GetState<Counter.CounterState>();
    int initialCount = counterState.Count;

    await Send(new Counter.CounterState.ThrowExceptionActionSet.Action("Exception that should not break subsequent actions"));

    await Send(new Counter.CounterState.IncrementCountActionSet.Action { Amount = 3 });

    Counter.CounterState currentStateCounterState = Store.GetState<Counter.CounterState>();
    currentStateCounterState.Count.ShouldBe(initialCount + 3);
  }
}
