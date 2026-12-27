# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 415b3083e1e8de7f7e743c02c91b05ce597d4b64..2444bfac8ff46c9009c8e9499191e64663fa2961
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending, and the Blazor initializer subscribes to the start and end events. No product file changed since round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Unchanged since round 3.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Tests now cover each of them, and the breadcrumb step count is covered through StepsBack. Unchanged since round 3.

### M4 — Severity: bug — Status: fixed

- Location: tests/timewarp-state-packaging-tests/package-files.cs:100

Violation, fixed. The new Plus initializer was rejected by the package file check that task 226 added on master. The check now accepts the fingerprinted initializer in the Plus package only and requires exactly one, paired with _content/TimeWarp.State.Plus. Unchanged since round 3.

### M5 — Severity: bug — Status: open

- Location: samples/02-action-tracking/wasm/sample-02-wasm/program.cs:43

Violation. Sample 02 no longer starts in Development. Trigger (produced): run sample 02. It lists the Plus assembly in timeWarpStateOptions.Assemblies, which registers RouteState, but it never calls AddTimeWarpStateRouting(). RouteState's only public constructor now needs RouteStackLocationReconciler, and WebAssemblyHostBuilder sets ValidateOnBuild in Development, so Build() throws. Before this task the sender-only constructor satisfied the container. Impact: a shipped sample fails at startup, and a reader who follows its overview gets the same error. Targeted check, run to confirm this one suspected bug: `dotnet run --project samples/02-action-tracking/wasm/sample-02-wasm --no-build -c Release --no-launch-profile -- --urls http://localhost:5992` with ASPNETCORE_ENVIRONMENT=Development, opened in headless Chromium. The console logged an AggregateException for RouteState, CannotResolveService RouteStackLocationReconciler, and blazor-error-ui was displayed. Fix: call AddTimeWarpStateRouting() after AddTimeWarpStateBlazor() in this program.cs and in the matching code block of samples/02-action-tracking/wasm/overview.md (after line 103). Also add the call to the program.cs block in samples/03-routing/wasm/overview.md (after line 106), which lists the Plus assembly without it although the sample's own code has it. Record a start of sample 02 in the browser under How to validate. Recurrence: ValidateOnBuild already catches this when a sample starts, but nothing starts sample 02 in the build or the unit tests. A smoke test that starts each WebAssembly sample would catch the next case, and is optional for this task.

## Reviewer notes

Reviewed the delta since round 3 (2ea4d492..2444bfac). Outside kanban it is one line: plus-host-tests.cs now calls AddTimeWarpStateRouting(). The change follows the stated contract, because the host lists the Plus assembly and RouteState now requires the reconciler. The assertions, ValidateOnBuild and ValidateScopes are unchanged, so the check is not weakened. The recorded results cover it with a build, 70 Plus tests, 56 DevTools tests and an audit.

The failure this line fixes applies to any host that lists the Plus assembly without routing, so I traced all of them. The test app and sample 03 register routing. Samples 05 and 06 leave Assemblies empty, so only their own assembly is used. The client integration host and the state lifetime test list Plus without routing, but they build the provider without validation and their tests do not resolve RouteState. Sample 02 lists Plus without routing and does validate at startup, and a browser run of the built sample confirmed that it fails (M5). The overviews for samples 02 and 03 omit the call as well.

The implementer restatement matches the task. The newer commits on origin/master touch only kanban files.

Screenshots: routes.png shows four matching titles and addresses, newest first, under the Go Back Page heading, with the matching menu item highlighted. tw-page-title.png shows only Go Back and Counter with their own addresses and no wrong Home entry. tw-breadcrumb.png shows Home and the earlier Counter address as links and the current Counter as plain text above the Counter heading. Its side menu still highlights Home, as earlier rounds noted, and this change does not touch that menu. Titles, placement and copy fit each page.

Conclusion: M1 to M4 are fixed and M5 is open.
