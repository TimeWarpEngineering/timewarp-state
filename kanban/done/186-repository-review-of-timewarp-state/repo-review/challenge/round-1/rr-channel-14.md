# RR-channel-14 by grok-4.7 (reviewer-grok)

RR-channel-14 Revise
Corrected claim: A request-token cancellation is stored as a failed span. Trigger, produced: the action’s `CancellationToken` is cancelled and the handler throws `OperationCanceledException` (circuit disconnect, navigation). `telemetry-behavior.cs:127-132` sets `ActivityStatusCode.Error` with `exception.Message` and calls `AddException`, which records the message and stack. `StateTransactionBehavior` (`state-transaction-behavior.cs:119-130,153-162`) and the Design region of `timewarp-state-options.cs` treat that exception as not a failure: no warning and no `ExceptionNotification`. No telemetry test covers cancellation, and no Design region says what a cancelled action should look like on a span. That rule belongs in the Design region of `telemetry-behavior.cs`. Fix: when the exception is `OperationCanceledException` and `cancellationToken.IsCancellationRequested`, do not set Error and do not call `AddException`; set a cancelled tag. Any other `OperationCanceledException`, including a timeout whose token is not the request token, stays Error with the exception event. The written fix leaves `AddException` in place, and that event is half of the impact it names.


Status: complete
