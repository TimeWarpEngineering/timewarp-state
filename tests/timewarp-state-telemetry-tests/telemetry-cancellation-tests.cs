#region Purpose
// Verify the span outcome and rethrow for cancellation in TelemetryBehavior.
#endregion

#region Design
// Cancel both sources before dispatch to reproduce a racing timeout without a timer.
// Await Handle directly because Should.ThrowAsync returns a TaskCanceledException and loses the original exception identity.
#endregion

namespace TelemetryCancellationTests;

public class Should_
{
  public async Task Tag_Request_Cancellation_Without_Recording_An_Error()
  {
    using CancellationTokenSource cancellationTokenSource = new();
    await cancellationTokenSource.CancelAsync();

    RecordedActivity recordedActivity = await RecordCancellation(cancellationTokenSource.Token, cancellationTokenSource.Token);

    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Unset);
    recordedActivity.StatusDescription.ShouldBeNull();
    recordedActivity.Tags.Single(keyValuePair => keyValuePair.Key == "timewarp.state.cancelled").Value.ShouldBe(true);
    recordedActivity.Events.ShouldBeEmpty();
  }

  public async Task Record_Independent_Timeout_As_Error_Even_When_Request_Is_Cancelled()
  {
    using CancellationTokenSource requestCancellationTokenSource = new();
    using CancellationTokenSource timeoutCancellationTokenSource = new();
    await requestCancellationTokenSource.CancelAsync();
    await timeoutCancellationTokenSource.CancelAsync();

    RecordedActivity recordedActivity = await RecordCancellation(requestCancellationTokenSource.Token, timeoutCancellationTokenSource.Token);

    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Error);
    recordedActivity.HasExceptionEvent.ShouldBeTrue();
    recordedActivity.Tags.Any(keyValuePair => keyValuePair.Key == "timewarp.state.cancelled").ShouldBeFalse();
  }

  public async Task Record_Linked_Token_As_Error_When_Request_Is_Cancelled()
  {
    using CancellationTokenSource requestCancellationTokenSource = new();
    using CancellationTokenSource linkedCancellationTokenSource =
      CancellationTokenSource.CreateLinkedTokenSource(requestCancellationTokenSource.Token);
    await requestCancellationTokenSource.CancelAsync();
    linkedCancellationTokenSource.IsCancellationRequested.ShouldBeTrue();

    RecordedActivity recordedActivity = await RecordCancellation(requestCancellationTokenSource.Token, linkedCancellationTokenSource.Token);

    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Error);
    recordedActivity.HasExceptionEvent.ShouldBeTrue();
    recordedActivity.Tags.Any(keyValuePair => keyValuePair.Key == "timewarp.state.cancelled").ShouldBeFalse();
  }

  public async Task Record_Tokenless_Cancellation_As_Error_When_Request_Has_No_Token()
  {
    RecordedActivity recordedActivity = await RecordCancellation(CancellationToken.None, CancellationToken.None);

    recordedActivity.StatusActivityStatusCode.ShouldBe(ActivityStatusCode.Error);
    recordedActivity.HasExceptionEvent.ShouldBeTrue();
  }

  private static async Task<RecordedActivity> RecordCancellation
  (
    CancellationToken requestCancellationToken,
    CancellationToken exceptionCancellationToken
  )
  {
    TelemetryBehavior<TelemetryTestState.ThrowAction, Unit> telemetryBehavior = new
    (
      NullLogger<TelemetryBehavior<TelemetryTestState.ThrowAction, Unit>>.Instance,
      new RecordingStore(new TelemetryTestState())
    );
    using ActivityListenerHarness activityListenerHarness = new();
    OperationCanceledException operationCanceledException = new(exceptionCancellationToken);

    try
    {
      await telemetryBehavior.Handle
      (
        new TelemetryTestState.ThrowAction(),
        (_, _) => throw operationCanceledException,
        requestCancellationToken
      );
    }
    catch (OperationCanceledException thrownOperationCanceledException)
    {
      thrownOperationCanceledException.ShouldBeSameAs(operationCanceledException);
      return activityListenerHarness.Activities.ShouldHaveSingleItem();
    }

    throw new ShouldAssertException("Expected TelemetryBehavior to rethrow the cancellation.");
  }
}
