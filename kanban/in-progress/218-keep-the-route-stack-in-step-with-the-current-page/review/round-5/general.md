# Review round 5 — general

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 2444bfac8ff46c9009c8e9499191e64663fa2961..f2af290e842ebf17589072053d30a1646cf8ba2d
- Round: 5
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending, and the Blazor initializer subscribes to the start and end events. No file under source/ changed since round 4.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Unchanged since round 4.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Tests now cover each of them, and the breadcrumb step count is covered through StepsBack. Unchanged since round 4.

### M4 — Severity: bug — Status: fixed

- Location: tests/timewarp-state-packaging-tests/package-files.cs:100

Violation, fixed. The new Plus JavaScript initializer was missing from the package file list, so packing failed once task 226 was merged. The packaging tests now require the fingerprinted initializer and its matching manifest entry. Unchanged since round 4.

### M5 — Severity: bug — Status: fixed

- Location: samples/02-action-tracking/wasm/sample-02-wasm/program.cs:44

Violation, fixed. Sample 02 listed the Plus assembly, which registers RouteState, without calling AddTimeWarpStateRouting(), so startup validation failed in Development. program.cs now makes the call after AddTimeWarpStateBlazor(), and global-usings.cs imports TimeWarp.State.Plus.Extensions. The sample 02 and sample 03 overviews show the same call and import. work.md records a Development-mode browser run in which Home and /demo rendered with no reconciler error.

### M6 — Severity: nit — Status: wontfix

- Location: samples/02-action-tracking/wasm/sample-02-wasm/program.cs:7

Opportunity. The Design region lists each service registration but not the new AddTimeWarpStateRouting() call. Trigger (produced): a reader of this sample, which has no routing features, sees the call with no reason beside it. Impact: someone could remove it as unused and bring M5 back. Fix: add one sentence saying that listing the Plus assembly registers RouteState, which needs the reconciler from AddTimeWarpStateRouting(). Recurrence: startup validation in Development already catches a removed call. Wontfix, decided by the reviewer: the region is incomplete, not wrong, and the sample overview gives the reason, so it does not justify another fix pass.

## Reviewer notes

Reviewed the delta from 2444bfac to f2af290e: four sample files plus the kitchen record. The sample 02 code change is correct. AddTimeWarpStateRouting() supplies the scoped reconciler that RouteState's only public constructor needs, and the import resolves from global-usings.cs. The code blocks in both overviews now match the registrations in the sample programs, apart from sample 03's explicit assembly list, which is valid with the new call. I searched for every host that lists the Plus assembly. The test app, sample 02 and the Plus host test all register routing. The client integration test host and the persistence host in state-lifetime-tests.cs do not. The persistence host builds without validation, and no file in the client integration tests names RouteState, so neither is a finding. Sample 05 uses Plus but does not list its assembly, so RouteState is not registered there. The recorded build, audit and browser run cover this delta. The branch merges with the local master ref without conflicts, and that ref adds only kanban changes. I opened all three screenshots. On Go Back Page the heading, the highlighted menu item and the top route entry agree, each title matches its address, and the delayed Home visit left no wrong pairing. The breadcrumb page shows Home and the earlier Counter address as links and the current Counter as plain text, under a matching Counter heading. In that screenshot the sidebar highlights Home while the page is /counter?id=2. That is the sample's menu, which this task does not change, so it is not a finding. One nit is recorded as wontfix (M6) and nothing is open.
