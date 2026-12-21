#region Purpose
// Proves StateTransactionBehavior leaves a newer clone in place when an overlapping action fails, and restores the
// earlier clone when no newer clone has been committed.
#endregion

#region Design
// Overlap tests share one behavior instance and interleave two next delegates with TaskCompletionSource. The store
// reference, not a timer, decides whether a failure restores its snapshot.
// Every TaskCompletionSource uses RunContinuationsAsynchronously, so SetResult never runs the waiting handler inline on the
// caller's stack. Each ordering is therefore carried by an explicit signal: a handler writes its shared fields before it signals,
// and the waiter reads them after the await. Every await on a signal or a Handle task goes through WithTimeout, so a broken
// interleaving fails with TimeoutException instead of hanging.

// The earlier handler runs synchronously up to its first await, so it has already signalled; the wait is a guard.
#endregion

namespace StateTransactionBehaviorTests;

public partial class Should_
{
  private static TaskCompletionSource<Unit> CreateSignal()
  {
    return new TaskCompletionSource<Unit>(TaskCreationOptions.RunContinuationsAsynchronously);
  }

  public async Task Keep_Later_Commit_When_Earlier_Action_Fails_After_Later_Action_Commits()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);

    TaskCompletionSource<Unit> taskCompletionSource = CreateSignal();
    TransactionTestState laterStateTransactionTestState = null!;

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> messageHandlerDelegate = async (_, _) =>
    {
      await taskCompletionSource.Task.WithTimeout();
      throw new InvalidOperationException("earlier action failed");
    };

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> laterNextMessageHandlerDelegate = (_, _) =>
    {
      laterStateTransactionTestState = (TransactionTestState)harness.StoreRecordingStore.CurrentState;
      laterStateTransactionTestState.Value = 42;
      taskCompletionSource.SetResult(Unit.Value);
      return new ValueTask<Unit>(Unit.Value);
    };

    Task earlier = harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      messageHandlerDelegate,
      CancellationToken.None
    ).AsTask();
    Task later = harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      laterNextMessageHandlerDelegate,
      CancellationToken.None
    ).AsTask();
    await Task.WhenAll(earlier, later).WithTimeout();

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(laterStateTransactionTestState);
    laterStateTransactionTestState.Value.ShouldBe(42);
    transactionTestState.Value.ShouldBe(5);
    harness.StoreRecordingStore.CurrentState.ShouldNotBeSameAs(transactionTestState);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(1);
    harness.PublisherRecordingPublisher.Publications[0].CancellationToken.ShouldBe(CancellationToken.None);
    harness.LoggerRecordingLogger.Entries.ShouldContain
    (
      logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_ConcurrentAdvanceEventId
    );
    harness.LoggerRecordingLogger.Entries.ShouldNotContain
    (
      logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_RestoringEventId
    );
  }

  public async Task Keep_Successor_Commit_When_Overlapping_Action_Fails_While_Earlier_Action_Is_In_Flight()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);

    TaskCompletionSource<Unit> taskCompletionSource = CreateSignal();
    TaskCompletionSource<Unit> successorCommittedTaskCompletionSource = CreateSignal();
    TaskCompletionSource<Unit> releaseEarlierTaskCompletionSource = CreateSignal();
    bool earlierInFlight = false;
    bool overlappingSawEarlierInFlight = false;
    TransactionTestState successorStateTransactionTestState = null!;

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> messageHandlerDelegate = async (_, _) =>
    {
      await taskCompletionSource.Task.WithTimeout();
      await harness.BehaviorStateTransactionBehavior.Handle
      (
        new TransactionTestState.ThrowAction(),
        (_, _) =>
        {
          successorStateTransactionTestState = (TransactionTestState)harness.StoreRecordingStore.CurrentState;
          successorStateTransactionTestState.Value = 77;
          return new ValueTask<Unit>(Unit.Value);
        },
        CancellationToken.None
      );
      earlierInFlight = true;
      successorCommittedTaskCompletionSource.SetResult(Unit.Value);
      await releaseEarlierTaskCompletionSource.Task.WithTimeout();
      earlierInFlight = false;
      return Unit.Value;
    };

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> overlappingNextMessageHandlerDelegate = async (_, _) =>
    {
      taskCompletionSource.SetResult(Unit.Value);
      await successorCommittedTaskCompletionSource.Task.WithTimeout();
      overlappingSawEarlierInFlight = earlierInFlight;
      throw new InvalidOperationException("overlapping action failed");
    };

    Task earlier = harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      messageHandlerDelegate,
      CancellationToken.None
    ).AsTask();
    Task overlapping = harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      overlappingNextMessageHandlerDelegate,
      CancellationToken.None
    ).AsTask();
    await overlapping.WithTimeout();
    releaseEarlierTaskCompletionSource.SetResult(Unit.Value);
    await earlier.WithTimeout();

    overlappingSawEarlierInFlight.ShouldBeTrue();
    earlierInFlight.ShouldBeFalse();
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(successorStateTransactionTestState);
    successorStateTransactionTestState.Value.ShouldBe(77);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(1);
    harness.LoggerRecordingLogger.Entries
      .Count(logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_ConcurrentAdvanceEventId)
      .ShouldBe(1);
    harness.LoggerRecordingLogger.Entries.ShouldNotContain
    (
      logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_RestoringEventId
    );
  }

  public async Task Restore_Earlier_Clone_When_Overlapping_Action_Fails_While_Earlier_Action_Is_In_Flight()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);

    TaskCompletionSource<Unit> taskCompletionSource = CreateSignal();
    TaskCompletionSource<Unit> releaseEarlierTaskCompletionSource = CreateSignal();
    bool earlierInFlight = false;
    bool overlappingSawEarlierInFlight = false;
    TransactionTestState earlierCloneTransactionTestState = null!;

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> messageHandlerDelegate = async (_, _) =>
    {
      earlierCloneTransactionTestState = (TransactionTestState)harness.StoreRecordingStore.CurrentState;
      earlierCloneTransactionTestState.Value = 3;
      earlierInFlight = true;
      taskCompletionSource.SetResult(Unit.Value);
      await releaseEarlierTaskCompletionSource.Task.WithTimeout();
      TransactionTestState liveTransactionTestState = (TransactionTestState)harness.StoreRecordingStore.CurrentState;
      liveTransactionTestState.Value = 11;
      earlierInFlight = false;
      return Unit.Value;
    };

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> overlappingNextMessageHandlerDelegate = (_, _) =>
    {
      TransactionTestState currentTransactionTestState = (TransactionTestState)harness.StoreRecordingStore.CurrentState;
      currentTransactionTestState.Value = 9;
      overlappingSawEarlierInFlight = earlierInFlight;
      return new ValueTask<Unit>(Task.FromException<Unit>(new InvalidOperationException("overlapping action failed")));
    };

    Task earlier = harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      messageHandlerDelegate,
      CancellationToken.None
    ).AsTask();
    await taskCompletionSource.Task.WithTimeout();
    Task overlapping = harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      overlappingNextMessageHandlerDelegate,
      CancellationToken.None
    ).AsTask();
    await overlapping.WithTimeout();

    overlappingSawEarlierInFlight.ShouldBeTrue();
    earlierInFlight.ShouldBeTrue();
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(earlierCloneTransactionTestState);
    earlierCloneTransactionTestState.Value.ShouldBe(3);
    harness.LoggerRecordingLogger.Entries.ShouldContain
    (
      logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_RestoringEventId
    );
    harness.LoggerRecordingLogger.Entries.ShouldNotContain
    (
      logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_ConcurrentAdvanceEventId
    );

    releaseEarlierTaskCompletionSource.SetResult(Unit.Value);
    await earlier.WithTimeout();

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(earlierCloneTransactionTestState);
    earlierCloneTransactionTestState.Value.ShouldBe(11);
    transactionTestState.Value.ShouldBe(5);
    harness.StoreRecordingStore.CurrentState.ShouldNotBeSameAs(transactionTestState);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(1);
  }
}
