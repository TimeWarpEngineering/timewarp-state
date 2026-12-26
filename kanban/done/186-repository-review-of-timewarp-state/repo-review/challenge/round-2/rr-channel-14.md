# RR-channel-14 by gpt-6.3-astra (reviewer-codex)

RR-channel-14 Revise

Opportunity. A cancelled request that throws `OperationCanceledException` produces an error span when telemetry is active. `telemetry-behavior.cs:127-132` sets Error and records the exception. `state-transaction-behavior.cs:119-130,153-166` suppresses the exception warning and notification for every `OperationCanceledException`, then rethrows. Neither establishes a telemetry cancellation policy.

Corrected remedy: define that policy in the telemetry Design region. For request cancellation, leave status unset, omit `AddException`, tag cancellation, and rethrow. Preserve errors for independent timeouts. Test both paths, including an unrelated cancellation coinciding with request cancellation. `IsCancellationRequested` alone cannot establish which token caused the exception.


Status: complete
