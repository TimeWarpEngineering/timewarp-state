#region Purpose
// Integration tests for ActionTrackingState and ActiveActionBehavior through the real pipeline.
#endregion

#region Design
// Starts the test app's [TrackAction] two- and five-second tasks without awaiting, waits 100 ms, and asserts they are
// tracked while running and cleared once they finish. These tests take real time (up to 5 seconds).

// Integration tests for ActionTrackingState and ActiveActionBehavior.
// Tests verify action tracking lifecycle through real pipeline.
// Arrange - ensure fresh state
// Act
// Assert
// Arrange
// Act - start action without awaiting to check tracking during execution
// We use a short delay action that has [TrackAction] attribute
// Give it a moment to start
// Assert - should be active during execution
// Wait for completion
// Assert - should no longer be active after completion
// Act & Assert - checking for an action type that's not active
// Act - start two actions without awaiting
// Give them a moment to start
// Assert - both should be tracked
// Wait for two-second task to complete
// Assert - only five-second task should still be active
// Wait for five-second task to complete
// Assert - neither should be active now
#endregion

namespace ActionTrackingTests;

public class ActionTracking_Should : BaseTest
{
  public ActionTracking_Should(ClientHost clientHost) : base(clientHost) { }

  private ActionTrackingState ActionTrackingState => Store.GetState<ActionTrackingState>();

  public void NotBeActive_Initially()
  {
    Store.RemoveState<ActionTrackingState>();

    ActionTrackingState actionTrackingState = Store.GetState<ActionTrackingState>();

    actionTrackingState.IsActive.ShouldBeFalse();
    actionTrackingState.ActiveActions.ShouldBeEmpty();
  }

  public async Task TrackAction_DuringExecution()
  {
    Store.RemoveState<ActionTrackingState>();
    ActionTrackingState.IsActive.ShouldBeFalse();
    
    Task actionTask = Send(new ApplicationState.TwoSecondTaskActionSet.Action());
    
    await Task.Delay(100);
    
    ActionTrackingState.IsActive.ShouldBeTrue();
    ActionTrackingState.IsAnyActive(typeof(ApplicationState.TwoSecondTaskActionSet.Action)).ShouldBeTrue();
    
    await actionTask;
    
    ActionTrackingState.IsActive.ShouldBeFalse();
  }

  public void ReturnFalse_ForUnknownActionType()
  {
    Store.RemoveState<ActionTrackingState>();
    
    ActionTrackingState.IsAnyActive(typeof(BlueState.IncrementCountActionSet.Action)).ShouldBeFalse();
  }

  public async Task TrackMultipleActions_Independently()
  {
    Store.RemoveState<ActionTrackingState>();
    ActionTrackingState.IsActive.ShouldBeFalse();
    
    Task twoSecondTask = Send(new ApplicationState.TwoSecondTaskActionSet.Action());
    Task fiveSecondTask = Send(new ApplicationState.FiveSecondTaskActionSet.Action());
    
    await Task.Delay(100);
    
    ActionTrackingState.IsActive.ShouldBeTrue();
    ActionTrackingState.ActiveActions.Count.ShouldBe(2);
    ActionTrackingState.IsAnyActive(typeof(ApplicationState.TwoSecondTaskActionSet.Action)).ShouldBeTrue();
    ActionTrackingState.IsAnyActive(typeof(ApplicationState.FiveSecondTaskActionSet.Action)).ShouldBeTrue();
    
    await twoSecondTask;
    
    ActionTrackingState.IsActive.ShouldBeTrue();
    ActionTrackingState.ActiveActions.Count.ShouldBe(1);
    ActionTrackingState.IsAnyActive(typeof(ApplicationState.TwoSecondTaskActionSet.Action)).ShouldBeFalse();
    ActionTrackingState.IsAnyActive(typeof(ApplicationState.FiveSecondTaskActionSet.Action)).ShouldBeTrue();
    
    await fiveSecondTask;
    
    ActionTrackingState.IsActive.ShouldBeFalse();
    ActionTrackingState.ActiveActions.ShouldBeEmpty();
  }
}
