# Review round 5 — merged

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 2444bfac8ff46c9009c8e9499191e64663fa2961..f2af290e842ebf17589072053d30a1646cf8ba2d
- Round: 5
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending, and the Blazor initializer subscribes to the start and end events. No file under source/ changed since round 4.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Unchanged since round 4.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Tests now cover each of them, and the breadcrumb step count is covered through StepsBack. Unchanged since round 4.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-state-packaging-tests/package-files.cs:100

Violation, fixed. The new Plus JavaScript initializer was missing from the package file list, so packing failed once task 226 was merged. The packaging tests now require the fingerprinted initializer and its matching manifest entry. Unchanged since round 4.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: samples/02-action-tracking/wasm/sample-02-wasm/program.cs:44

Violation, fixed. Sample 02 listed the Plus assembly, which registers RouteState, without calling AddTimeWarpStateRouting(), so startup validation failed in Development. program.cs now makes the call after AddTimeWarpStateBlazor(), and global-usings.cs imports TimeWarp.State.Plus.Extensions. The sample 02 and sample 03 overviews show the same call and import. work.md records a Development-mode browser run in which Home and /demo rendered with no reconciler error.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: samples/02-action-tracking/wasm/sample-02-wasm/program.cs:7

Opportunity. The Design region lists each service registration but not the new AddTimeWarpStateRouting() call. Trigger (produced): a reader of this sample, which has no routing features, sees the call with no reason beside it. Impact: someone could remove it as unused and bring M5 back. Fix: add one sentence saying that listing the Plus assembly registers RouteState, which needs the reconciler from AddTimeWarpStateRouting(). Recurrence: startup validation in Development already catches a removed call. Wontfix, decided by the reviewer: the region is incomplete, not wrong, and the sample overview gives the reason, so it does not justify another fix pass.

## Evidence

- evidence/tw-breadcrumb.png
- evidence/tw-page-title.png
- evidence/routes.png

## Reviewer summary

Round 5 review of task 218 at f2af290e, covering the changes since round 4. M5 is fixed, M1 to M4 stay fixed, and nothing is open.

What changed: sample 02 now calls AddTimeWarpStateRouting(), with the import in global-usings.cs. The sample 02 and sample 03 overviews show the same call and explain why it is needed. The sample 03 overview also gained the AddGeneratedMediator and AddTimeWarpStateBlazor calls that the sample's own code already had.

I read every host that lists the Plus assembly. The only ones still without the routing call are the client integration test host and the persistence test host in state-lifetime-tests.cs. The persistence host builds its container without validation. No file in the client integration tests names RouteState, so I raised no finding on either.

I recorded one new nit as wontfix (M6): the Design region in sample 02's program.cs lists the service registrations but not the new routing call. The overview explains it, so it does not justify another fix pass. That makes the disposition accepted-exceptions.

I ran no build, tests, audit, hooks or targeted check. The implementer recorded a clean build, an audit with 45 passed and 0 failed, and a Development-mode browser run of sample 02. In that run Home and /demo rendered, the action went active and then idle, and there was no reconciler error. The run also noted a 404 for Sample02Wasm.styles.css. This task did not touch that link.

Still to do: local CI last failed after round 3 and has not been repeated since the fixes, so it must pass before merge. timewarp-architecture must add AddTimeWarpStateRouting() when it upgrades. The implementer's restatement matches the task, so there is no misread to record. I added the round 5 status to Results in work.md.
