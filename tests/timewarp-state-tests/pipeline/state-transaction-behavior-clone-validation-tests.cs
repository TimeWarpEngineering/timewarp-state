#region Purpose
// Proves StateTransactionBehavior rejects a clone that copies the Guid or leaves it empty, and fails clearly when a
// state has no clone at all.
#endregion

#region Design
// EqualGuidState.Clone is MemberwiseClone, so Guid is copied. EmptyGuidState.Clone returns Guid.Empty.
// ThrowingConstructorState is not ICloneable and not a State<T>, so the registry has no generated clone and Clone throws
// InvalidOperationException. The clone is made outside the behavior's try, so none of these touch the store or publish.
#endregion

namespace StateTransactionBehaviorTests;

public partial class Should_
{
  public async Task Throw_InvalidCloneException_When_Clone_Copies_Guid()
  {
    EqualGuidState equalGuidState = new(Guid.NewGuid());
    Harness<EqualGuidState.ThrowAction> harness = CreateHarness<EqualGuidState.ThrowAction>(equalGuidState);

    InvalidCloneException invalidCloneException = await Should.ThrowAsync<InvalidCloneException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle
      (
        new EqualGuidState.ThrowAction(),
        (_, _) => new ValueTask<Unit>(Unit.Value),
        CancellationToken.None
      )
    );

    invalidCloneException.EnclosingStateType.ShouldBe(typeof(EqualGuidState));
    invalidCloneException.CloneCause.ShouldBe(InvalidCloneException.Cause.EqualGuid);
    invalidCloneException.Message.ShouldContain("equal Guid");
    invalidCloneException.Message.ShouldContain("[CloneShared]");
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(equalGuidState);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();
  }

  public async Task Throw_InvalidCloneException_When_Clone_Guid_Is_Empty()
  {
    EmptyGuidState emptyGuidState = new(Guid.NewGuid());
    Harness<EmptyGuidState.ThrowAction> harness = CreateHarness<EmptyGuidState.ThrowAction>(emptyGuidState);

    InvalidCloneException invalidCloneException = await Should.ThrowAsync<InvalidCloneException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle
      (
        new EmptyGuidState.ThrowAction(),
        (_, _) => new ValueTask<Unit>(Unit.Value),
        CancellationToken.None
      )
    );

    invalidCloneException.EnclosingStateType.ShouldBe(typeof(EmptyGuidState));
    invalidCloneException.CloneCause.ShouldBe(InvalidCloneException.Cause.EmptyGuid);
    invalidCloneException.Message.ShouldContain("empty Guid");
    invalidCloneException.Message.ShouldContain("construct the clone so the initializer runs");
    invalidCloneException.Message.ShouldContain("[CloneShared]");
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(emptyGuidState);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();
  }

  public async Task Throw_When_State_Has_No_Clone()
  {
    ThrowingConstructorState throwingConstructorState = new(seed: 1);
    throwingConstructorState.Guid.ShouldNotBe(Guid.Empty);
    Harness<ThrowingConstructorState.ThrowAction> harness =
      CreateHarness<ThrowingConstructorState.ThrowAction>(throwingConstructorState);

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle
      (
        new ThrowingConstructorState.ThrowAction(),
        (_, _) => new ValueTask<Unit>(Unit.Value),
        CancellationToken.None
      )
    );

    invalidOperationException.Message.ShouldContain(nameof(ThrowingConstructorState));
    invalidOperationException.Message.ShouldContain("ICloneable");
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(throwingConstructorState);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();
  }
}
