# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 31684fc3bac98bc898a50efda1b7188498b1c721..9c21e47c66732e9b15dc1cc6379a56557bad6827
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/timewarp-state-tests/javascript-interop/json-request-handler-dispatch-tests.cs:23

Opportunity. The RR-blazor-10 fix has no test and no recorded validation. Trigger (produced): a later edit moves the log back before the await, or drops the await. Every test file listed under How to validate still passes, because the handler tests build JsonRequestHandler with NullLogger and RecordingSender completes synchronously. The two recorded smokes check only the script and the browser console, not the .NET log. Impact: the rule that 'Request Handled' means the action completed can regress unnoticed, and the record does not show it was ever checked. Fix: add tests to this file using the existing SharedTestFixtures.RecordingLogger<JsonRequestHandler>. (1) With a sender held on a TaskCompletionSource, assert there is no event id 202 entry while the send is pending and exactly one after it completes. (2) With a sender that faults, assert that Handle throws and there is no event id 202 entry. Then name the tests and their result in work.md under How to validate. Recurrence: those tests.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-state/event-ids.cs:38

Opportunity. JsonRequestHandledEventId (202) is named "JsonRequestReceived", the same name as event 201 on the line above. Trigger (produced): any Debug log reader that filters by event name sees both the start and the completion of a dispatch as 'JsonRequestReceived'. Impact: the completion event can be told apart only by its id or message text. Fix: rename it to "JsonRequestHandled". Recurrence: a test that EventId names are unique. Wontfix here: it predates this change, the file is not in the diff, and the card says to change only what it names. Recorded as a possible follow-up.

## Reviewer notes

Reviewed the product diff (json-request-handler.cs, timewarp-state.ts, the compiled script and its source map), the task and its restatement, the recorded Results, the JavaScript interop tests, the interop documentation, and the evidence screenshot.

Correctness: Handle is now async and logs only after the send completes. Rejections that used to throw synchronously now arrive as a faulted task. The only callers found in this repo are the JavaScript invoke, which awaits, and tests that await or use Should.Throw on a Task-returning lambda, so they still observe the exception. The script sends the same arguments as before. The compiled script matches the TypeScript, and the source map's embedded source is identical to the TypeScript file. That was checked with one small read-only comparison, run because a stale map was the one suspected risk in the rebuilt output. logger.js is kept and the initializer module still imports it. The new error text agrees with the handler, which registers on first render. The Design region line about the await was updated to match the code. The interop documentation does not mention the removed console line, so there is no drift.

Scope: the change stays within the three items on the card, and the restatement matches the task.

Record: the build, the audit and two smokes are recorded, but nothing covers the .NET log order, which is M1. A mislabelled event name that predates this change is recorded as M2, wontfix.

Screenshot: the 'JavaScript Interop Test' heading matches the selected navigation item and the page content. The count reads 10 beside the increment-by-7 button, in Server interactive mode, and the layout is clean. The page's wording is unchanged by this task.
