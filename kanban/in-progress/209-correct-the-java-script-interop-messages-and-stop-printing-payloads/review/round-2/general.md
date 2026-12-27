# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9c21e47c66732e9b15dc1cc6379a56557bad6827..bafcf94cccfae01b8cbbf8e0f34a482ff1d16110
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-tests/javascript-interop/json-request-handler-dispatch-tests.cs:40

Opportunity. The RR-blazor-10 fix had no test and no recorded validation. Trigger (produced): a later edit moves the log back before the await, or drops the await, and every listed test still passes. Impact: the rule that 'Request Handled' means the action completed could regress unnoticed. Fix: test the log order with a pending send and with a faulted send, and record the result. Fixed in 2b43ef4b: Log_Handled_Only_After_Send_Completes finds no event 202 while the send is pending and exactly one after it completes; Skip_Handled_Log_When_Send_Faults sees the original exception and no event 202. work.md names both tests and records them as passed. Recurrence: those tests.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-state/event-ids.cs:38

Opportunity. JsonRequestHandledEventId (202) is named "JsonRequestReceived", the same name as event 201 on the line above. Trigger (produced): any Debug log reader that filters by event name sees both the start and the completion of a dispatch as 'JsonRequestReceived'. Impact: the completion event can be told apart only by its id or message text. Fix: rename it to "JsonRequestHandled". Recurrence: a test that EventId names are unique. Wontfix here: it predates this change, the file is not in the diff, and the card says to change only what it names. Recorded as a possible follow-up.

## Reviewer notes

Reviewed the delta 9c21e47c..bafcf94c: the dispatch test file and the kitchen record. Also re-read JsonRequestHandler.Handle, the shared RecordingLogger, event-ids.cs, the task and its restatement.

M1: the new tests exercise both cases round 1 asked for. The pending-send test uses a TaskCompletionSource, and asserts that the send started and that the dispatch task is not complete before it checks the log, so it catches both an early log and a dropped await. The faulted-send test checks that the same exception instance reaches the caller. The test helper changes are optional parameters, so existing tests keep the null logger and a send that completes immediately.

Record: How to validate now gives the command, the expected results and the outcome for the new tests. The count of 13 matches the public tests in the file.

Scope: no product source changed in this delta, and the restatement still matches the task. M2 is unchanged and stays wontfix. No new findings.

Screenshot: the 'JavaScript Interop Test' heading matches the selected navigation item and the page content. The count reads 10 beside the increment-by-7 button in Server interactive mode, and the layout is clean.
