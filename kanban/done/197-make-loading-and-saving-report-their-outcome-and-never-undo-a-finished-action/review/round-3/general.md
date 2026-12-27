# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 0d1fb9130e78d2e8c852654d9ddf408a814cfb45..747c9a665fb3242102579a96088986e3969a3afe
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, fixed. Reloading a live state could lose a finished action from memory and storage. The load result is now published only after the read ends, TryRollback commits only over the instance seen when the read began, and a failed reload keeps the previous usable result. Unchanged since round 2.

### M2 — Severity: bug — Status: fixed

- Location: tests/test-app-end-to-end-tests/client-page-tests.cs:15

Violation, fixed. No pipeline ran the sample 06 render check. It is now an MSTest method, and scripts/e2e.cs hosts sample 06 on a second port. Unchanged since round 2.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:82

Opportunity, fixed. A finished action went unsaved when the caller's token was cancelled. The save now checks the state's lifetime token and writes with CancellationToken.None. Unchanged since round 2.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:51

Opportunity, fixed. Three behaviors could throw after next and roll back a finished action. Each now catches and logs its nested send or publish, with a test. Unchanged since round 2.

### M5 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Opportunity, fixed. Real storage failures were logged only at Debug. They now log a warning, and only the prerender case stays at Debug. Unchanged since round 2.

### M6 — Severity: suggestion — Status: fixed

- Location: documentation/topics/persistence.md:70

Opportunity, documentation drift, fixed. The persistence topic now explains the four load outcomes, the backup key and the save rules. Unchanged since round 2.

### M7 — Severity: nit — Status: fixed

- Location: tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:94

Opportunity, fixed. The page copy contradicted the page. It now says the current render mode is Server, which matches the screenshot. Unchanged since round 2.

### M8 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, constructed. A reload can still overwrite an action whose async handler was already running when the reload began. Trigger (constructed): a persistent state with an async handler, and Load() called while that handler is awaiting; no org repo has both. Impact: the older stored value replaces the result in memory. Fix: count running and finished actions per state type and skip the commit when one ran during the read. Recurrence: a persistence-tests.cs case with an async handler running when Load() starts. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M9 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Violation, constructed. The prerender filter misses the message ASP.NET Core uses when a host has no interactive server components. Trigger (constructed): a host with only AddInteractiveWebAssemblyComponents that prerenders a persistent state; no org host does this. Impact: one misleading warning per persistent state on each prerender. Fix: also match 'static rendering'. Recurrence: add that message to Warn_On_Storage_Failure_But_Only_Debug_On_Prerender. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M10 — Severity: nit — Status: wontfix

- Location: tests/test-app/test-app-client/features/event-stream/pipeline/event-stream-behavior.cs:38

Violation, constructed. The test app's EventStreamBehavior sends its 'Completed' event after next with no catch, against the rule in assembly-marker.cs. Trigger (constructed): RethrowHandlerExceptions with a failing AddEvent, or EventStreamState removed during that send; the test app sets up neither. Impact: the outer action would be rolled back. Fix: catch and log around the second AddEventToStream call. Recurrence: a test like Return_The_Response_When_Publishing_Fails. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M11 — Severity: bug — Status: open

- Location: tests/test-app-end-to-end-tests/go-back-page-tests.cs:73

Violation. The new route wait can be satisfied by the page being left, so the Go Back test can still fail on timing. Navigate checks the URL and then current-render-mode. The pages use per-page InteractiveAuto under a static router, so enhanced navigation changes the URL before the new content arrives. The old page still shows 'Server' (or 'WebAssembly'), and the check passes at once. The next click can then abandon a page before RouteState records it. The same gap exists at line 63, after the first Go Back click. The Design region's claim that the test 'waits for each destination to become interactive' is therefore not true.

Trigger (produced): a slow page response on a busy machine. Local CI failed in this test.

Evidence: one targeted Playwright script repeated the test's waits in Server mode against the published test app, because a full e2e run would not show which page satisfied the wait. With no added delay, 8 of 8 full runs passed, but in 5 of them at least one wait passed while the previous page's heading was still showing. With the /CounterPage and /GoBackPage responses delayed, the 50 ms run passed and the 150, 300 and 1000 ms runs failed: 'Go Back 2' landed on /ChangeRoutePage or / instead of /CounterPage.

Impact: an intermittent e2e failure that blocks local CI and the PR pipeline.

Fix: after the URL check, wait for something only the destination shows, such as its heading (ChangeRoutePage uses h3, the others h1), and only then check the render mode. Do the same for JavaScriptInteropPage after the first Go Back click. RouteState records a page asynchronously after it renders, so before each Go Back click also wait for the Route Stack list on GoBackPage to show the expected entries in order.

Recurrence: put this in one PageUtilities navigation helper that requires the destination heading, and check it once with a delayed route response.

## Reviewer notes

I reviewed the changes since round 2 (30d119a0..747c9a66). They touch four end-to-end test files and the kitchen, with no product code. I read them against the recorded local CI failure, the test app pages, the static router and the RouteState actions that build the route stack.

The saved counter wait is correct. It checks both GUIDs and both counts in browser storage before the reload. PersistenceTestPage shows the GUID element only after storage has loaded, so the added WaitForAsync is a real wait and not a no-op. Moving the storage check into PageUtilities also removed a duplicate and made it stricter.

The Go Back wait is not sufficient. The page being left can satisfy it, and one targeted browser check reproduced a wrong destination when page responses were slow. That is M11.

No assertion was removed or loosened to get the tests passing. The goal restatement still matches the task, so there is no misread to record. The recorded results cover the changed files. They say plainly that the exact cause of the CI failure was not established.

Both screenshots are unchanged since round 2. The server persistence page's title, Server render mode, counts of 6 and 5, and instructions agree with each other. The navigation screenshot shows the menu without the two removed render pages. Its body text predates the copy fix, and the other screenshot shows the current text.
