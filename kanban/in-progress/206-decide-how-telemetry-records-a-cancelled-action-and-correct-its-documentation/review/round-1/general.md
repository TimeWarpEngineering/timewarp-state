# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6431c628bb01dc8c79ebb8e41c07d46c76ee4817..a9d555f25799027d04deb1e02027a073b4862acb
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-state-telemetry/telemetry-behavior.cs:127

Opportunity. The rule leaves out linked tokens, so some real request cancellations are still recorded as errors and nothing says so. Trigger (produced): the request is cancelled while HttpClient.GetFromJsonAsync reads the response body. The exception then carries HttpClient's internal linked token, not the request token. This repo's handler at tests/test-app/test-app-client/features/weather-forecast/actions/weather-forecasts-state.fetch-weather-forecasts.cs:41 makes that call. A handler that links the request token to its own timeout and lets the exception escape has the same result. Targeted check: a scratch file run with `dotnet run probe.cs`, to see which token the exception carries. Cancelling while waiting for headers gave sameToken=True; cancelling during the body gave requestCancelled=True sameToken=False. Impact: that span gets Error status and an exception event, which is what RR-channel-14 set out to stop. A reader of the Design region or readme would not expect it, because both contrast the request token only with an independent timeout. Fix: keep the token comparison, since a linked token cannot be told from an independent one and the card wants unrelated timeouts to stay errors. State the limit in the TelemetryBehavior Design region and in the paragraph at source/timewarp-state-telemetry/readme.md:54: an exception carrying a token linked to the request token is recorded as an error, with GetFromJsonAsync body reads as the example. Say that a handler can avoid it by catching OperationCanceledException and calling cancellationToken.ThrowIfCancellationRequested() before rethrowing. Recurrence: add a case to telemetry-cancellation-tests.cs with a token linked to the cancelled request token, asserting the documented outcome.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-state-devtools-export/readme.md:59

Opportunity (documentation drift). This change adds the public constant InspectorCapture.CancelledTagName, but the Wire contract section of the Export readme, which lists the InspectorCapture tag and event constants by name, does not include it. Trigger (produced): a viewer author reads that list to learn which tags to handle. Impact: a cancelled span reaches the viewer with status Unset, and the tag that explains it is missing from the documented contract. Fix: add `CancelledTagName` to the list, after `ActionTagName` to match the source order. Recurrence: optionally assert the literal "timewarp.state.cancelled" in tests/timewarp-state-devtools-tests/inspector-capture-tests.cs beside the other wire values.

## Reviewer notes

I reviewed the full diff against the task card, the restated goal and the recorded Results. I also read the code it reaches: StateTransactionBehavior, StateInitializationPreProcessor, ActiveActionBehavior, StateSnapshotRecorder, SpanIngestMapping, InspectorCapture and the exporter readmes.

Correctness: the new catch filter needs both a cancelled request token and an exception carrying that same token. StateTransactionBehavior (order 300) creates the linked action token and passes it inward, so TelemetryBehavior (order 350) and the handler compare the same token, including when a state is removed. The original exception is rethrown on both paths. The new tag is additive and is copied to the inspector as text, so no schema version bump is needed. The gap is an exception that carries a token linked further down, which stays an error without being documented (M1).

Documentation: the statements about exception data, Debug-level skips, the two ingest routes, the browser exporter and the status table match the code. The Export readme's constant list was not updated for the new tag (M2).

Tests and record: the three tests cover request cancellation, an independent timeout racing a cancelled request, and a tokenless cancellation. No check was weakened. The record shows a clean build and audit, and says plainly that the tests were compiled and left for CI to run. Earlier tasks in this repo recorded Fixie tests the same way, so I raised no finding.

The restated goal matches the task. Conclusion: no bugs, two suggestions open.
