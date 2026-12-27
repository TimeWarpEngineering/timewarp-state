#region Purpose
// [SuppressRender] skips re-render; IInternalAction still re-renders.
#endregion

#region Design
// A Harness builds one RenderSubscriptionsPostProcessor per action kind over real Subscriptions,
// with a TestableComponent that counts re-renders. RenderTestState's nested actions cover
// user, [SuppressRender], and internal cases.
#endregion

namespace RenderSubscriptionsPostProcessorTests;

public class Should_
{
  public async Task ReRender_Subscribers_When_Storage_Replaces_Their_State()
  {
    Subscriptions subscriptions = new(NullLogger<Subscriptions>.Instance);
    TestableComponent testableComponent = new("loaded");
    subscriptions.Add<RenderTestState>(testableComponent);
    StateLoadedRenderHandler stateLoadedRenderHandler = new(subscriptions);

    await stateLoadedRenderHandler.Handle(new StateLoadedNotification(typeof(RenderTestState)), CancellationToken.None);

    testableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task Skip_ReRender_When_Action_Has_SuppressRender()
  {
    Harness harness = CreateHarness();

    await harness.SilentProcessorRenderSubscriptionsPostProcessor.Handle
    (
      new RenderTestState.SilentAction(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(0);
  }

  public async Task ReRender_When_Action_Is_Not_Suppressed()
  {
    Harness harness = CreateHarness();

    await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
    (
      new RenderTestState.UserAction(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task ReRender_When_Action_Is_Internal_Without_SuppressRender()
  {
    Harness harness = CreateHarness();

    await harness.InternalProcessorRenderSubscriptionsPostProcessor.Handle
    (
      new RenderTestState.InternalAction(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task Propagate_Handler_Failure_Without_ReRendering()
  {
    Harness harness = CreateHarness();
    RenderTestState.UserAction userAction = new();
    InvalidOperationException? invalidOperationException = null;
    try
    {
      await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
      (
        userAction,
        (_, _) => throw new InvalidOperationException("handler failed"),
        CancellationToken.None
      );
    }
    catch (InvalidOperationException exceptionInvalidOperationException)
    {
      invalidOperationException = exceptionInvalidOperationException;
    }

    invalidOperationException.ShouldNotBeNull();
    invalidOperationException.Message.ShouldBe("handler failed");
    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(0);
  }

  private static Harness CreateHarness()
  {
    Subscriptions subscriptions = new(NullLogger<Subscriptions>.Instance);
    TestableComponent testableComponent = new("render-1");
    subscriptions.Add<RenderTestState>(testableComponent);

    return new Harness
    {
      ComponentTestableComponent = testableComponent,
      UserProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.UserAction, object>>.Instance,
        subscriptions
      ),
      SilentProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.SilentAction, object>>.Instance,
        subscriptions
      ),
      InternalProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.InternalAction, object>>.Instance,
        subscriptions
      )
    };
  }

  private sealed class Harness
  {
    public required TestableComponent ComponentTestableComponent { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.UserAction, object> UserProcessorRenderSubscriptionsPostProcessor { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.SilentAction, object> SilentProcessorRenderSubscriptionsPostProcessor { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.InternalAction, object> InternalProcessorRenderSubscriptionsPostProcessor { get; init; }
  }

  [NotTest]
  private sealed class RenderTestState : IState
  {
    public ISender<ClientPipeline> Sender { get; set; } = null!;
    public Guid Guid { get; } = Guid.Empty;
    public void Initialize() { }
    public void CancelOperations() { }

    public sealed class UserAction : IAction;

    [SuppressRender]
    public sealed class SilentAction : IAction;

    public sealed class InternalAction : IInternalAction;
  }

  [NotTest]
  private sealed class TestableComponent : ITimeWarpStateComponent
  {
    public string Id { get; }
    public int ReRenderCount { get; private set; }

    public TestableComponent(string id) => Id = id;
    public void ReRender() => ReRenderCount++;
    public bool ShouldReRender(Type stateType) => true;
  }
}
