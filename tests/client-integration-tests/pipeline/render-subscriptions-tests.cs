#region Purpose
// Check that a client dispatch re-renders subscribers of the affected state.
#endregion

#region Design
// Send through the real pipeline and count calls to the subscribed component.
#endregion

namespace RenderSubscriptionsTests;

public class RenderSubscriptions_Should : BaseTest
{
  public RenderSubscriptions_Should(ClientHost clientHost) : base(clientHost) { }

  public async Task ReRender_Subscribers_After_Send()
  {
    var testableComponent = new TestableComponent("blue");
    Subscriptions.Add<BlueState>(testableComponent);

    await Send(new BlueState.IncrementCountActionSet.Action { Amount = 1 });

    testableComponent.ReRenderCount.ShouldBe(1);
  }

  private sealed class TestableComponent : ITimeWarpStateComponent
  {
    public string Id { get; }
    public int ReRenderCount { get; private set; }

    public TestableComponent(string id) => Id = id;
    public void ReRender() => ReRenderCount++;
    public bool ShouldReRender(Type stateType) => true;
  }
}
