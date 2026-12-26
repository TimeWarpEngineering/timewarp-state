# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5b54b5aad320d38d4fea86ade4a0080f324b35de..61860b367e54ba738f61ac21b7940b47202799d6
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: .editorconfig:301

Opportunity (documentation drift). The comment explaining why TWA0036 is off still lists "one DevTools timestamp". That timestamp was in source/timewarp-state-devtools/components/inspector/ActionDetail.razor, which this change deletes. Trigger (produced): anyone reading the comment after this merge. Impact: a stale reason in a comment; the severity setting is still correct because of the sample and test-app weather dates. Fix: drop "and one DevTools timestamp" from the sentence. Recurrence: none needed. Wontfix: it changes no behavior and does not justify a fix pass; edit it the next time that block changes.

## Reviewer notes

Reviewed the full diff against origin/master, the original task card, the implementer's restatement, tasks 176 and 186 (RR-channel-10, T6), and the recorded results. The restatement matches the card, so there is no misread to record.

Deletion: the viewer, App and Hosting projects are gone, along with their solution entries, nuspec allow-list entries, packaging test cases, suppression-baseline entries, ignore rule and the unused Aspire.Hosting pin. The remaining mentions of the removed APIs are historical release notes and the beta.11 migration page. No other org repository's code uses the two packages. The version and package pin bumps are audit-fix policy.

Sample 04: the AppHost adds only the server, and the server already adds the OTLP exporter when Aspire supplies the endpoint. YamlDotNet is now referenced directly because Hosting used to bring it in. The sample overview matches the new behavior, including that browser actions do not reach the dashboard.

Tests: SpanIngestHandler checks the method and URL, reads the real envelope, and fails the test on a five-second timeout. The framework-activity test still fails if a framework span leaks, because the first envelope must hold exactly one item. The dropped tests covered only the deleted endpoints, log, UI and hosting code. The schema version rule, writer stamping, capture filter, publisher and discovery route keep their tests. The 51 recorded tests match the methods present.

Evidence page: in the Aspire trace screenshot, the title names the sample-04-server click event, one resource is listed, and CounterState.IncrementCountActionSet.Action is nested under it, as the sample text says.

The Design regions that say only the AppHost sets TIMEWARP_STATE_DEVTOOLS_ENDPOINT are still accurate for the org, because the timewarp-architecture AppHost sets it. RR-delivery-12's passage is in timewarp-dev-tools and is covered by its open task 070.

Conclusion: no open findings; one comment-drift nit recorded as wontfix.
