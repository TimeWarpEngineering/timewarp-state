# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 415b3083e1e8de7f7e743c02c91b05ce597d4b64..2444bfac8ff46c9009c8e9499191e64663fa2961
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending, and the Blazor initializer subscribes to the start and end events. No product file changed since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Unchanged since round 3.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Tests now cover each of them, and the breadcrumb step count is covered through StepsBack. Unchanged since round 3.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-state-packaging-tests/package-files.cs:100

Violation, fixed. The new Plus initializer was rejected by the package file check that task 226 added on master. The check now accepts the fingerprinted initializer in the Plus package only and requires exactly one, paired with _content/TimeWarp.State.Plus. Unchanged since round 3.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: samples/02-action-tracking/wasm/sample-02-wasm/program.cs:43

Violation. Sample 02 no longer starts in Development. Trigger (produced): run sample 02. It lists the Plus assembly in timeWarpStateOptions.Assemblies, which registers RouteState, but it never calls AddTimeWarpStateRouting(). RouteState's only public constructor now needs RouteStackLocationReconciler, and WebAssemblyHostBuilder sets ValidateOnBuild in Development, so Build() throws. Before this task the sender-only constructor satisfied the container. Impact: a shipped sample fails at startup, and a reader who follows its overview gets the same error. Targeted check, run to confirm this one suspected bug: `dotnet run --project samples/02-action-tracking/wasm/sample-02-wasm --no-build -c Release --no-launch-profile -- --urls http://localhost:5992` with ASPNETCORE_ENVIRONMENT=Development, opened in headless Chromium. The console logged an AggregateException for RouteState, CannotResolveService RouteStackLocationReconciler, and blazor-error-ui was displayed. Fix: call AddTimeWarpStateRouting() after AddTimeWarpStateBlazor() in this program.cs and in the matching code block of samples/02-action-tracking/wasm/overview.md (after line 103). Also add the call to the program.cs block in samples/03-routing/wasm/overview.md (after line 106), which lists the Plus assembly without it although the sample's own code has it. Record a start of sample 02 in the browser under How to validate. Recurrence: ValidateOnBuild already catches this when a sample starts, but nothing starts sample 02 in the build or the unit tests. A smoke test that starts each WebAssembly sample would catch the next case, and is optional for this task.

## Evidence

- evidence/tw-breadcrumb.png
- evidence/tw-page-title.png
- evidence/routes.png

## Reviewer summary

Round 4 review of task 218 at 2444bfac, covering the changes since round 3. One new bug is open (M5): sample 02 no longer starts. M1 to M4 stay fixed.

What changed: one line. The Plus host test now calls AddTimeWarpStateRouting(). That is correct and does not weaken the test. The test lists the Plus assembly, which registers RouteState, and this task deliberately makes RouteState need the routing registration. The test still validates every service and still checks that persistence is absent.

M5: the failed local CI test pointed at a wider problem, so I looked for other hosts with the same setup. Sample 02 (action tracking) also lists the Plus assembly and never calls AddTimeWarpStateRouting(). WebAssembly hosts validate their services at startup in Development, so the sample now stops with an error instead of loading. The fix is one line in its program.cs and the same line in its overview. The sample 03 overview omits the call too, although its code has it. Earlier rounds missed this, and neither the unit tests nor the build starts this sample.

Checks: I read the change, every host that lists the Plus assembly, the recorded results and all three screenshots. I ran one targeted check for M5: I served the already-built sample 02 without rebuilding and opened it in headless Chromium. The browser console showed the missing RouteStackLocationReconciler error and the page showed Blazor's error bar. I stopped that server afterwards. I ran no build, test suite, audit or hooks. The implementer recorded a clean build, 70 of 70 Plus tests, 56 of 56 DevTools tests and an audit with no failures.

Still to do: fix M5, then pass local CI. The last local CI run failed on the Plus host test and has not been repeated since that fix. The client integration tests also list Plus without routing, but that host does not validate at startup and its tests never use RouteState, so I raised no finding there. timewarp-architecture must add AddTimeWarpStateRouting() when it upgrades.

The implementer's restatement matches the task, so there is no misread to record. I added the round 4 status to Results in work.md.

## Reviewer detail

fix pass needed for open findings M5
