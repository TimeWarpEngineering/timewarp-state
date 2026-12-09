#region Purpose
// Proves the generated clone of a [CloneShared] service state keeps the injected services across StateTransactionBehavior actions.
#endregion

#region Design
// Keep_Injected_Services_Across_Two_Actions uses the generated clone of ServiceState. Two successful actions must leave the
// same non-null logger, HttpClient, and NavigationManager on the live state. next only captures what it sees into locals;
// every assertion runs after Handle, because the behavior would swallow an assertion failure thrown inside next.
// The service logger is a RecordingLogger so the log call made inside next is observable.

// Both ticks logged through the shared service logger, with the count each handler saw before it incremented.
#endregion

namespace StateTransactionBehaviorTests;

public partial class Should_
{
  public async Task Keep_Injected_Services_Across_Two_Actions()
  {
    RecordingLogger<ServiceState> recordingLogger = new();
    using HttpClient httpClient = new();
    NavigationManager navigationManager = new TestNavigationManager();
    ServiceState serviceState = new(recordingLogger, httpClient, navigationManager);
    Harness<ServiceState.TickAction> harness = CreateHarness<ServiceState.TickAction>(serviceState);

    List<ServiceState> seenByHandler = [];
    string? baseUriSeenByHandler = null;
    HttpClient? httpClientSeenByHandlerHttpClient = null;

    MessageHandlerDelegate<ServiceState.TickAction, Unit> messageHandlerDelegate = (_, _) =>
    {
      ServiceState currentServiceState = (ServiceState)harness.StoreRecordingStore.GetState(typeof(ServiceState));
      seenByHandler.Add(currentServiceState);
      currentServiceState.Logger.LogInformation("tick {Count}", currentServiceState.Count);
      baseUriSeenByHandler = currentServiceState.NavigationManager.BaseUri;
      httpClientSeenByHandlerHttpClient = currentServiceState.HttpClient;
      currentServiceState.Count++;
      return new ValueTask<Unit>(Unit.Value);
    };

    await harness.BehaviorStateTransactionBehavior.Handle(new ServiceState.TickAction(), messageHandlerDelegate, CancellationToken.None);
    ServiceState afterFirstServiceState = (ServiceState)harness.StoreRecordingStore.CurrentState;
    afterFirstServiceState.ShouldNotBeSameAs(serviceState);
    afterFirstServiceState.Count.ShouldBe(1);
    afterFirstServiceState.Logger.ShouldBeSameAs(recordingLogger);
    afterFirstServiceState.HttpClient.ShouldBeSameAs(httpClient);
    afterFirstServiceState.NavigationManager.ShouldBeSameAs(navigationManager);
    seenByHandler.Count.ShouldBe(1);
    seenByHandler[0].ShouldBeSameAs(afterFirstServiceState);

    await harness.BehaviorStateTransactionBehavior.Handle(new ServiceState.TickAction(), messageHandlerDelegate, CancellationToken.None);
    ServiceState afterSecondServiceState = (ServiceState)harness.StoreRecordingStore.CurrentState;
    afterSecondServiceState.ShouldNotBeSameAs(afterFirstServiceState);
    afterSecondServiceState.ShouldNotBeSameAs(serviceState);
    afterSecondServiceState.Count.ShouldBe(2);
    afterSecondServiceState.Logger.ShouldBeSameAs(recordingLogger);
    afterSecondServiceState.HttpClient.ShouldBeSameAs(httpClient);
    afterSecondServiceState.NavigationManager.ShouldBeSameAs(navigationManager);
    afterSecondServiceState.Guid.ShouldNotBe(serviceState.Guid);
    afterSecondServiceState.Guid.ShouldNotBe(afterFirstServiceState.Guid);
    seenByHandler.Count.ShouldBe(2);
    seenByHandler[1].ShouldBeSameAs(afterSecondServiceState);
    baseUriSeenByHandler.ShouldBe("https://example.test/");
    httpClientSeenByHandlerHttpClient.ShouldBeSameAs(httpClient);
    serviceState.Count.ShouldBe(0);
    harness.PublisherRecordingPublisher.Publications.ShouldBeEmpty();

    recordingLogger.Entries.Count.ShouldBe(2);
    recordingLogger.Entries[0].LevelLogLevel.ShouldBe(LogLevel.Information);
    recordingLogger.Entries[0].Message.ShouldBe("tick 0");
    recordingLogger.Entries[1].Message.ShouldBe("tick 1");
  }
}
