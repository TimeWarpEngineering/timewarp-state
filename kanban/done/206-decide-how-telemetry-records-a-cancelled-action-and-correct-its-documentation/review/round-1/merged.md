# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6431c628bb01dc8c79ebb8e41c07d46c76ee4817..a9d555f25799027d04deb1e02027a073b4862acb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-telemetry/telemetry-behavior.cs:127

Opportunity. The rule leaves out linked tokens, so some real request cancellations are still recorded as errors and nothing says so. Trigger (produced): the request is cancelled while HttpClient.GetFromJsonAsync reads the response body. The exception then carries HttpClient's internal linked token, not the request token. This repo's handler at tests/test-app/test-app-client/features/weather-forecast/actions/weather-forecasts-state.fetch-weather-forecasts.cs:41 makes that call. A handler that links the request token to its own timeout and lets the exception escape has the same result. Targeted check: a scratch file run with `dotnet run probe.cs`, to see which token the exception carries. Cancelling while waiting for headers gave sameToken=True; cancelling during the body gave requestCancelled=True sameToken=False. Impact: that span gets Error status and an exception event, which is what RR-channel-14 set out to stop. A reader of the Design region or readme would not expect it, because both contrast the request token only with an independent timeout. Fix: keep the token comparison, since a linked token cannot be told from an independent one and the card wants unrelated timeouts to stay errors. State the limit in the TelemetryBehavior Design region and in the paragraph at source/timewarp-state-telemetry/readme.md:54: an exception carrying a token linked to the request token is recorded as an error, with GetFromJsonAsync body reads as the example. Say that a handler can avoid it by catching OperationCanceledException and calling cancellationToken.ThrowIfCancellationRequested() before rethrowing. Recurrence: add a case to telemetry-cancellation-tests.cs with a token linked to the cancelled request token, asserting the documented outcome.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-devtools-export/readme.md:59

Opportunity (documentation drift). This change adds the public constant InspectorCapture.CancelledTagName, but the Wire contract section of the Export readme, which lists the InspectorCapture tag and event constants by name, does not include it. Trigger (produced): a viewer author reads that list to learn which tags to handle. Impact: a cancelled span reaches the viewer with status Unset, and the tag that explains it is missing from the documented contract. Fix: add `CancelledTagName` to the list, after `ActionTagName` to match the source order. Recurrence: optionally assert the literal "timewarp.state.cancelled" in tests/timewarp-state-devtools-tests/inspector-capture-tests.cs beside the other wire values.

## Reviewer summary

Round 1 review of a9d555f2 (effort 1, general). There are no bugs and two open suggestions, so this needs a short fix pass.

The change does what the card proposes. TelemetryBehavior tags a request cancellation with timewarp.state.cancelled=true, leaves the status Unset, records no exception event and rethrows. An independent timeout stays an error. The token comparison is right in the real pipeline: StateTransactionBehavior passes one linked action token down, so telemetry and the handler see the same token. The documentation corrections match the code: exception data with snapshots off, Debug-level skips, two ingest routes and the browser exporter.

M1: some real request cancellations are still recorded as errors, because the exception carries a token linked to the request token. HttpClient.GetFromJsonAsync does this when it is cancelled while reading the body, and this repo's test app calls it that way. The rule does not mention the limit. M2: the Export readme's list of wire constants leaves out the new CancelledTagName.

I ran one targeted check for M1: a scratch C# file outside the repo, run with `dotnet run probe.cs`, to see which token a cancelled GetFromJsonAsync call carries. I ran no build, test suite or audit. The recorded build and audit passed. The three new tests are recorded as compiled, not as run, so CI has to run them.

The restated goal matches the task, so I recorded no misread. I added the round 1 review note to Results in work.md. Outside this card's named scope, samples/04-telemetry/overview.md and samples/overview.md still describe spans as metadata-only with Ok/Error or success/failure. I did not raise that as a finding.

## Reviewer detail

fix pass needed for open findings M1, M2
