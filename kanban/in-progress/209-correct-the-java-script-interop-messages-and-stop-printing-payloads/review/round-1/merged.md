# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 31684fc3bac98bc898a50efda1b7188498b1c721..9c21e47c66732e9b15dc1cc6379a56557bad6827
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-state-tests/javascript-interop/json-request-handler-dispatch-tests.cs:23

Opportunity. The RR-blazor-10 fix has no test and no recorded validation. Trigger (produced): a later edit moves the log back before the await, or drops the await. Every test file listed under How to validate still passes, because the handler tests build JsonRequestHandler with NullLogger and RecordingSender completes synchronously. The two recorded smokes check only the script and the browser console, not the .NET log. Impact: the rule that 'Request Handled' means the action completed can regress unnoticed, and the record does not show it was ever checked. Fix: add tests to this file using the existing SharedTestFixtures.RecordingLogger<JsonRequestHandler>. (1) With a sender held on a TaskCompletionSource, assert there is no event id 202 entry while the send is pending and exactly one after it completes. (2) With a sender that faults, assert that Handle throws and there is no event id 202 entry. Then name the tests and their result in work.md under How to validate. Recurrence: those tests.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state/event-ids.cs:38

Opportunity. JsonRequestHandledEventId (202) is named "JsonRequestReceived", the same name as event 201 on the line above. Trigger (produced): any Debug log reader that filters by event name sees both the start and the completion of a dispatch as 'JsonRequestReceived'. Impact: the completion event can be told apart only by its id or message text. Fix: rename it to "JsonRequestHandled". Recurrence: a test that EventId names are unique. Wontfix here: it predates this change, the file is not in the diff, and the card says to change only what it names. Recorded as a possible follow-up.

## Evidence

- timewarp-state.png

## Reviewer summary

Round 1 review of task 209 at 9c21e47c. All three product fixes are correct and stay inside the card.

- RR-blazor-09: the JavaScript error now names <TimeWarpJavaScriptInterop /> and the first interactive render, in both the TypeScript source and the shipped script.
- RR-blazor-10: JsonRequestHandler.Handle awaits the send and then logs "Request Handled", so a failed action no longer logs it.
- RR-blazor-12: the console line that printed each payload is gone, and logger.js is kept.

The implementer's restatement matches the task, so there is no misread to record.

One finding is open. M1: nothing tests or validates the new log order in Handle. Every listed handler test uses NullLogger, and the recorded smokes only cover the browser side. The test project already has RecordingLogger<T>, so the test is small.

One finding is recorded as wontfix. M2: event id 202 (handled) carries the name "JsonRequestReceived". That was there before this change and is outside the card, so it is a possible follow-up.

I did not run the build, the tests or the audit. The record reports a clean build and an audit with 0 failures and 4 warnings. It lists the test files as run by CI and reports no local test run. I ran one small read-only script, which confirmed that the source map's embedded source equals the TypeScript file. I viewed the screenshot; the page is fine. I edited no files.

## Reviewer detail

fix pass needed for open findings M1
