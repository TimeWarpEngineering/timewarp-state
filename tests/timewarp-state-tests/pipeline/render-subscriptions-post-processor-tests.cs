#region Purpose
// [SuppressRender] skips re-render; IInternalAction still re-renders; instance flags do not leak.
#endregion

#region Design
// A Harness builds one RenderSubscriptionsPostProcessor per action kind over real Subscriptions and
// RenderSubscriptionContext, with a TestableComponent that counts re-renders. RenderTestState's nested actions cover
// user, [SuppressRender], internal and unrelated cases.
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

  public async Task Not_Leak_Suppression_To_Later_Dispatch_Of_Same_Action_Type()
  {
    Harness harness = CreateHarness();
    RenderTestState.UserAction userAction = new();
#pragma warning disable CS0618
    harness.RenderSubscriptionContext.EnsureAction(userAction, shouldFireSubscriptions: false);
#pragma warning restore CS0618

    await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
    (
      userAction,
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(0);

    await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
    (
      new RenderTestState.UserAction(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task Not_Leak_Suppression_To_Other_Action_Types()
  {
    Harness harness = CreateHarness();
    RenderTestState.UserAction userAction = new();
#pragma warning disable CS0618
    harness.RenderSubscriptionContext.EnsureAction(userAction, shouldFireSubscriptions: false);
#pragma warning restore CS0618

    await harness.OtherProcessorRenderSubscriptionsPostProcessor.Handle
    (
      new RenderTestState.OtherAction(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(1);

    await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
    (
      userAction,
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task Skip_ReRender_Only_For_The_Registered_Instance()
  {
    Harness harness = CreateHarness();
    RenderTestState.UserAction userAction = new();
    RenderTestState.UserAction liveActionUserAction = new();
#pragma warning disable CS0618
    harness.RenderSubscriptionContext.EnsureAction(userAction, shouldFireSubscriptions: false);
#pragma warning restore CS0618

    await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
    (
      liveActionUserAction,
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(1);
  }

  public async Task Clear_Instance_Flag_When_Next_Throws()
  {
    Harness harness = CreateHarness();
    RenderTestState.UserAction userAction = new();
#pragma warning disable CS0618
    harness.RenderSubscriptionContext.EnsureAction(userAction, shouldFireSubscriptions: false);
#pragma warning restore CS0618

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
    harness.RenderSubscriptionContext.ShouldFireSubscriptionsForAction(userAction).ShouldBeTrue();
  }

  public async Task Clear_Instance_Flag_After_Successful_Handle()
  {
    Harness harness = CreateHarness();
    RenderTestState.UserAction userAction = new();
#pragma warning disable CS0618
    harness.RenderSubscriptionContext.EnsureAction(userAction, shouldFireSubscriptions: false);
#pragma warning restore CS0618

    await harness.UserProcessorRenderSubscriptionsPostProcessor.Handle
    (
      userAction,
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    harness.ComponentTestableComponent.ReRenderCount.ShouldBe(0);
    harness.RenderSubscriptionContext.ShouldFireSubscriptionsForAction(userAction).ShouldBeTrue();
  }

  private static Harness CreateHarness()
  {
    Subscriptions subscriptions = new(NullLogger<Subscriptions>.Instance);
    RenderSubscriptionContext renderSubscriptionContext = new();
    TestableComponent testableComponent = new("render-1");
    subscriptions.Add<RenderTestState>(testableComponent);

    return new Harness
    {
      ComponentTestableComponent = testableComponent,
      RenderSubscriptionContext = renderSubscriptionContext,
      UserProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.UserAction, object>>.Instance,
        subscriptions,
        renderSubscriptionContext
      ),
      SilentProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.SilentAction, object>>.Instance,
        subscriptions,
        renderSubscriptionContext
      ),
      InternalProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.InternalAction, object>>.Instance,
        subscriptions,
        renderSubscriptionContext
      ),
      OtherProcessorRenderSubscriptionsPostProcessor = new
      (
        NullLogger<RenderSubscriptionsPostProcessor<RenderTestState.OtherAction, object>>.Instance,
        subscriptions,
        renderSubscriptionContext
      )
    };
  }

  private sealed class Harness
  {
    public required TestableComponent ComponentTestableComponent { get; init; }
    public required RenderSubscriptionContext RenderSubscriptionContext { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.UserAction, object> UserProcessorRenderSubscriptionsPostProcessor { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.SilentAction, object> SilentProcessorRenderSubscriptionsPostProcessor { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.InternalAction, object> InternalProcessorRenderSubscriptionsPostProcessor { get; init; }
    public required RenderSubscriptionsPostProcessor<RenderTestState.OtherAction, object> OtherProcessorRenderSubscriptionsPostProcessor { get; init; }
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

    public sealed class OtherAction : IAction;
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
