#region Purpose
// Proves StateTransactionBehavior commits a successful handler's clone, rolls back on handler failure, publishes
// ExceptionNotification with CancellationToken.None for non-cancellation errors, rethrows OperationCanceledException
// without a notification, and rethrows other handler exceptions only when RethrowHandlerExceptions is set.
#endregion

#region Design
// Constructs StateTransactionBehavior directly over a RecordingStore and RecordingPublisher through CreateHarness.
// TransactionTestState implements ICloneable so the clone is predictable; next mutates the live state and then fails,
// so a rollback shows up as the original instance with its original value. Observations from inside next are not asserted
// there: the behavior catches handler exceptions, so assertions run after Handle returns.

// Cancellation is never published, with or without the rethrow option.
#endregion

namespace StateTransactionBehaviorTests;

public partial class Should_
{
  public async Task Commit_Replaced_State_When_Handler_Succeeds()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);
    IState? state = null;

    await harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      (_, _) =>
      {
        state = harness.StoreRecordingStore.CurrentState;
        ((TransactionTestState)state).Value = 42;
        return new ValueTask<Unit>(Unit.Value);
      },
      CancellationToken.None
    );

    TransactionTestState committedTransactionTestState = harness.StoreRecordingStore.CurrentState.ShouldBeOfType<TransactionTestState>();
    committedTransactionTestState.ShouldNotBeSameAs(transactionTestState);
    committedTransactionTestState.ShouldBeSameAs(state);
    committedTransactionTestState.Value.ShouldBe(42);
    committedTransactionTestState.Guid.ShouldNotBe(transactionTestState.Guid);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();
    harness.LoggerRecordingLogger.Entries.ShouldNotContain(logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_RestoringEventId);
  }

  public async Task Rollback_And_Publish_Notification_When_Handler_Throws_On_Cancelled_Token()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);
    using CancellationTokenSource cancellationTokenSource = new();
    cancellationTokenSource.Cancel();

    await harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      MutateThenThrow(harness.StoreRecordingStore, new InvalidOperationException("handler failed")),
      cancellationTokenSource.Token
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(1);
    harness.PublisherRecordingPublisher.Publications[0].CancellationToken.ShouldBe(CancellationToken.None);
    ExceptionNotification exceptionNotification =
      harness.PublisherRecordingPublisher.Publications[0].Notification.ShouldBeOfType<ExceptionNotification>();
    exceptionNotification.Exception.ShouldBeOfType<InvalidOperationException>();
  }

  public async Task Not_Rethrow_Non_Cancellation_Exception_With_Default_Options()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);

    Unit unit = await harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.ThrowAction(),
      MutateThenThrow(harness.StoreRecordingStore, new InvalidOperationException("handler failed")),
      CancellationToken.None
    );

    unit.ShouldBe(default);
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(1);
    ExceptionNotification exceptionNotification =
      harness.PublisherRecordingPublisher.Publications[0].Notification.ShouldBeOfType<ExceptionNotification>();
    exceptionNotification.RequestType.ShouldBe(typeof(TransactionTestState.ThrowAction));
    exceptionNotification.RequestName.ShouldBe(typeof(TransactionTestState.ThrowAction).FullName);
    exceptionNotification.Exception.Message.ShouldBe("handler failed");
    harness.LoggerRecordingLogger.Entries.ShouldContain(logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_RestoringEventId);
  }

  public async Task Include_Action_Set_In_Notification_When_Nested_Action_Fails()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.FailActionSet.Action> harness =
      CreateHarness<TransactionTestState.FailActionSet.Action>(transactionTestState);

    await harness.BehaviorStateTransactionBehavior.Handle
    (
      new TransactionTestState.FailActionSet.Action(),
      (_, _) => throw new InvalidOperationException("handler failed"),
      CancellationToken.None
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    ExceptionNotification exceptionNotification =
      harness.PublisherRecordingPublisher.Publications.Single().Notification.ShouldBeOfType<ExceptionNotification>();
    exceptionNotification.RequestName.ShouldBe(typeof(TransactionTestState.FailActionSet.Action).FullName);
  }

  public async Task Rollback_Without_Notification_When_Handler_Throws_OperationCanceledException()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);

    await Should.ThrowAsync<OperationCanceledException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle
      (
        new TransactionTestState.ThrowAction(),
        MutateThenThrow(harness.StoreRecordingStore, new OperationCanceledException()),
        CancellationToken.None
      )
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();
  }

  public async Task Rollback_Without_Notification_When_OperationCanceledException_Uses_Cancelled_Token()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness(transactionTestState);
    using CancellationTokenSource cancellationTokenSource = new();
    cancellationTokenSource.Cancel();

    MessageHandlerDelegate<TransactionTestState.ThrowAction, Unit> messageHandlerDelegate = (_, cancellationToken) =>
    {
      ((TransactionTestState)harness.StoreRecordingStore.CurrentState).Value = 99;
      return new ValueTask<Unit>(Task.FromException<Unit>(new OperationCanceledException(cancellationToken)));
    };

    await Should.ThrowAsync<OperationCanceledException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle(new TransactionTestState.ThrowAction(), messageHandlerDelegate, cancellationTokenSource.Token)
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();
  }

  public async Task Rethrow_Handler_Exception_After_Notification_When_Option_Is_Set()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness
    (
      transactionTestState,
      timeWarpStateOptions => timeWarpStateOptions.RethrowHandlerExceptions = true
    );

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle
      (
        new TransactionTestState.ThrowAction(),
        MutateThenThrow(harness.StoreRecordingStore, new InvalidOperationException("handler failed")),
        CancellationToken.None
      )
    );

    invalidOperationException.Message.ShouldBe("handler failed");
    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(1);
    harness.PublisherRecordingPublisher.Publications[0].CancellationToken.ShouldBe(CancellationToken.None);
  }

  public async Task Rethrow_OperationCanceledException_Without_Notification_When_Option_Is_Set()
  {
    TransactionTestState transactionTestState = CreateOriginalState();
    Harness<TransactionTestState.ThrowAction> harness = CreateHarness
    (
      transactionTestState,
      timeWarpStateOptions => timeWarpStateOptions.RethrowHandlerExceptions = true
    );

    await Should.ThrowAsync<OperationCanceledException>
    (
      async () => await harness.BehaviorStateTransactionBehavior.Handle
      (
        new TransactionTestState.ThrowAction(),
        MutateThenThrow(harness.StoreRecordingStore, new OperationCanceledException()),
        CancellationToken.None
      )
    );

    harness.StoreRecordingStore.CurrentState.ShouldBeSameAs(transactionTestState);
    transactionTestState.Value.ShouldBe(5);
    harness.PublisherRecordingPublisher.Publications.Count.ShouldBe(0);
    harness.LoggerRecordingLogger.Entries.ShouldContain(logEntry => logEntry.EventId == EventIds.StateTransactionBehavior_RestoringEventId);
  }
}
