#region Purpose
// Integration tests for Subscriptions: add, de-duplicate, remove, ShouldReRender and per-state targeting.
#endregion

#region Design
// Uses the scoped Subscriptions service with a TestableComponent double that counts ReRender calls; no Blazor renderer
// is involved. Each test uses its own component ids.

// Arrange
// Act
// Assert
// Act - add same component twice
// Assert - should only render once (not duplicated)
// Assert - no re-renders after removal
// Assert - should not re-render when ShouldReRender returns false
// Act - only trigger CounterState subscribers
// Assert - all components should be re-rendered
#endregion

namespace SubscriptionsTests;

public class Subscriptions_Should : BaseTest
{
  public Subscriptions_Should(ClientHost clientHost) : base(clientHost) { }

  public void AddSubscription_AndTriggerReRender()
  {
    var testableComponent = new TestableComponent("test-component-1");
    
    Subscriptions.Add<CounterState>(testableComponent);
    Subscriptions.ReRenderSubscribers<CounterState>();

    testableComponent.ReRenderCount.ShouldBe(1);
  }

  public void NotAddDuplicate_ForSameComponentAndState()
  {
    var testableComponent = new TestableComponent("test-component-2");
    
    Subscriptions.Add<CounterState>(testableComponent);
    Subscriptions.Add<CounterState>(testableComponent);
    Subscriptions.ReRenderSubscribers<CounterState>();

    testableComponent.ReRenderCount.ShouldBe(1);
  }

  public void RemoveAllSubscriptions_ForComponent()
  {
    var testableComponent = new TestableComponent("test-component-3");
    Subscriptions.Add<CounterState>(testableComponent);
    Subscriptions.Add<BlueState>(testableComponent);

    Subscriptions.Remove(testableComponent);
    Subscriptions.ReRenderSubscribers<CounterState>();
    Subscriptions.ReRenderSubscribers<BlueState>();

    testableComponent.ReRenderCount.ShouldBe(0);
  }

  public void RespectShouldReRender_ReturnValue()
  {
    var testableComponent = new TestableComponent("test-component-4") { ShouldReRenderValue = false };
    Subscriptions.Add<CounterState>(testableComponent);

    Subscriptions.ReRenderSubscribers<CounterState>();

    testableComponent.ReRenderCount.ShouldBe(0);
  }

  public void OnlyReRender_MatchingStateType()
  {
    var testableComponent = new TestableComponent("counter-component");
    var blueComponentTestableComponent = new TestableComponent("blue-component");
    
    Subscriptions.Add<CounterState>(testableComponent);
    Subscriptions.Add<BlueState>(blueComponentTestableComponent);

    Subscriptions.ReRenderSubscribers<CounterState>();

    testableComponent.ReRenderCount.ShouldBe(1);
    blueComponentTestableComponent.ReRenderCount.ShouldBe(0);
  }

  public void ReRenderMultipleComponents_ForSameState()
  {
    var testableComponent = new TestableComponent("multi-component-1");
    var component2TestableComponent = new TestableComponent("multi-component-2");
    var component3TestableComponent = new TestableComponent("multi-component-3");
    
    Subscriptions.Add<CounterState>(testableComponent);
    Subscriptions.Add<CounterState>(component2TestableComponent);
    Subscriptions.Add<CounterState>(component3TestableComponent);

    Subscriptions.ReRenderSubscribers<CounterState>();

    testableComponent.ReRenderCount.ShouldBe(1);
    component2TestableComponent.ReRenderCount.ShouldBe(1);
    component3TestableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task Keep_The_Action_And_Continue_When_The_Middle_Subscriber_Throws()
  {
    TestableComponent firstTestableComponent = new("firstTestableComponent");
    TestableComponent middleTestableComponent = new("middleTestableComponent") { ThrowOnCheck = true };
    TestableComponent lastTestableComponent = new("lastTestableComponent");
    Subscriptions.Add<CounterState>(firstTestableComponent).Add<CounterState>(middleTestableComponent).Add<CounterState>(lastTestableComponent);
    CounterState originalCounterState = Store.GetState<CounterState>();

    await Send(new CounterState.IncrementCountActionSet.Action());
    CounterState cloneCounterState = Store.GetState<CounterState>();
    cloneCounterState.ShouldNotBeSameAs(originalCounterState);
    cloneCounterState.Count.ShouldBe(originalCounterState.Count);
    middleTestableComponent.ReRenderCount.ShouldBe(1);

    middleTestableComponent.ThrowOnCheck = false;
    middleTestableComponent.ThrowOnRender = true;
    await Send(new CounterState.IncrementCountActionSet.Action { Amount = 2 });
    Store.GetState<CounterState>().Count.ShouldBe(originalCounterState.Count + 2);
    firstTestableComponent.ReRenderCount.ShouldBe(2);
    lastTestableComponent.ReRenderCount.ShouldBe(2);
    GC.KeepAlive(middleTestableComponent);
  }

  private class TestableComponent : ITimeWarpStateComponent
  {
    public string Id { get; }
    public int ReRenderCount { get; private set; }
    public bool ShouldReRenderValue { get; set; } = true;

    public TestableComponent(string id) => Id = id;
    public bool ThrowOnCheck { get; set; }
    public bool ThrowOnRender { get; set; }

    public void ReRender()
    {
      if (ThrowOnRender) throw new InvalidOperationException("Render failed");
      ReRenderCount++;
    }

    public bool ShouldReRender(Type stateType) =>
      ThrowOnCheck ? throw new InvalidOperationException("Check failed") : ShouldReRenderValue;
  }
}
