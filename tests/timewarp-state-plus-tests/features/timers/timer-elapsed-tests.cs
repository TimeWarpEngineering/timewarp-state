#region Purpose
// TimerState.PublishElapsedAsync publishes on a Task, logs handler failures, and the notification can restart a timer.
#endregion

#region Design
// Calls the internal publish method. A one-hour timer does not elapse during the test. The restart callback is the
// one the notification carries.
#endregion

namespace TimerElapsed_;

public class TimerElapsed_Should
{
  public void Post_To_The_Original_Context_When_Cloned_Without_A_Current_Context()
  {
    SynchronizationContext? previousSynchronizationContext = SynchronizationContext.Current;
    SynchronizationContext circuitSynchronizationContext = A.Fake<SynchronizationContext>();
    try
    {
      SynchronizationContext.SetSynchronizationContext(circuitSynchronizationContext);
      using TimerState originalTimerState = Create(new ListLogger(), new RecordingPublisher(), "hourly");
      SynchronizationContext.SetSynchronizationContext(null);
      using TimerState clonedTimerState = (TimerState)originalTimerState.Clone();

      clonedTimerState.DispatchElapsed("hourly");

      A.CallTo(() => circuitSynchronizationContext.Post(A<SendOrPostCallback>._, null)).MustHaveHappenedOnceExactly();
    }
    finally
    {
      SynchronizationContext.SetSynchronizationContext(previousSynchronizationContext);
    }
  }

  public async Task Publish_The_Notification_And_Restart_The_Named_Timer()
  {
    ListLogger listLogger = new();
    RecordingPublisher recordingPublisher = new();
    using TimerState timerState = Create(listLogger, recordingPublisher, "hourly");

    await timerState.PublishElapsedAsync("hourly");

    recordingPublisher.Notifications.Count.ShouldBe(1);
    TimerElapsedNotification timerElapsedNotification = recordingPublisher.Notifications[0].ShouldBeOfType<TimerElapsedNotification>();
    timerElapsedNotification.TimerName.ShouldBe("hourly");

    timerElapsedNotification.RestartTimer();

    listLogger.EventIds.ShouldContain(EventIds.MultiTimerPostProcessor_TimerRestartedEventId.Id);
  }

  public async Task Log_And_Complete_When_A_Handler_Throws()
  {
    ListLogger listLogger = new();
    RecordingPublisher recordingPublisher = new() { ThrowOnPublish = true };
    using TimerState timerState = Create(listLogger, recordingPublisher, "hourly");

    await timerState.PublishElapsedAsync("hourly");

    listLogger.Levels.ShouldContain(LogLevel.Error);
    listLogger.EventIds.ShouldContain(EventIds.MultiTimerPostProcessor_TimerElapsedFailedEventId.Id);
  }

  private static TimerState Create(ListLogger listLogger, RecordingPublisher recordingPublisher, string timerName)
  {
    MultiTimerOptions multiTimerOptions = new();
    multiTimerOptions.Timers[timerName] = new TimerConfig { Duration = 3_600_000, ResetOnActivity = false };
    TimerState timerState = new(Options.Create(multiTimerOptions), listLogger, recordingPublisher);
    timerState.Initialize();
    return timerState;
  }

  private sealed class RecordingPublisher : IPublisher<ClientPipeline>
  {
    public List<object> Notifications { get; } = [];

    public bool ThrowOnPublish { get; init; }

    public ValueTask Publish(object notification, CancellationToken cancellationToken = default)
    {
      if (ThrowOnPublish)
      {
        throw new InvalidOperationException("handler failed");
      }

      Notifications.Add(notification);
      return ValueTask.CompletedTask;
    }

    public ValueTask Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
      where TNotification : INotification =>
      Publish((object)notification!, cancellationToken);
  }

  private sealed class ListLogger : ILogger<TimerState>
  {
    public List<LogLevel> Levels { get; } = [];

    public List<int> EventIds { get; } = [];

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => new Scope();

    private sealed class Scope : IDisposable
    {
      public void Dispose() {}
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>
    (
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter
    )
    {
      Levels.Add(logLevel);
      EventIds.Add(eventId.Id);
    }
  }
}
