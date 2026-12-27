# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 0d1fb9130e78d2e8c852654d9ddf408a814cfb45..747c9a665fb3242102579a96088986e3969a3afe
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, fixed. Reloading a live state could lose a finished action from memory and storage. The load result is now published only after the read ends, TryRollback commits only over the instance seen when the read began, and a failed reload keeps the previous usable result. Unchanged since round 2.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/test-app-end-to-end-tests/client-page-tests.cs:15

Violation, fixed. No pipeline ran the sample 06 render check. It is now an MSTest method, and scripts/e2e.cs hosts sample 06 on a second port. Unchanged since round 2.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:82

Opportunity, fixed. A finished action went unsaved when the caller's token was cancelled. The save now checks the state's lifetime token and writes with CancellationToken.None. Unchanged since round 2.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:51

Opportunity, fixed. Three behaviors could throw after next and roll back a finished action. Each now catches and logs its nested send or publish, with a test. Unchanged since round 2.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Opportunity, fixed. Real storage failures were logged only at Debug. They now log a warning, and only the prerender case stays at Debug. Unchanged since round 2.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/persistence.md:70

Opportunity, documentation drift, fixed. The persistence topic now explains the four load outcomes, the backup key and the save rules. Unchanged since round 2.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:94

Opportunity, fixed. The page copy contradicted the page. It now says the current render mode is Server, which matches the screenshot. Unchanged since round 2.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, constructed. A reload can still overwrite an action whose async handler was already running when the reload began. Trigger (constructed): a persistent state with an async handler, and Load() called while that handler is awaiting; no org repo has both. Impact: the older stored value replaces the result in memory. Fix: count running and finished actions per state type and skip the commit when one ran during the read. Recurrence: a persistence-tests.cs case with an async handler running when Load() starts. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M9 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Violation, constructed. The prerender filter misses the message ASP.NET Core uses when a host has no interactive server components. Trigger (constructed): a host with only AddInteractiveWebAssemblyComponents that prerenders a persistent state; no org host does this. Impact: one misleading warning per persistent state on each prerender. Fix: also match 'static rendering'. Recurrence: add that message to Warn_On_Storage_Failure_But_Only_Debug_On_Prerender. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M10 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/test-app/test-app-client/features/event-stream/pipeline/event-stream-behavior.cs:38

Violation, constructed. The test app's EventStreamBehavior sends its 'Completed' event after next with no catch, against the rule in assembly-marker.cs. Trigger (constructed): RethrowHandlerExceptions with a failing AddEvent, or EventStreamState removed during that send; the test app sets up neither. Impact: the outer action would be rolled back. Fix: catch and log around the second AddEventToStream call. Recurrence: a test like Return_The_Response_When_Publishing_Fails. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M11 — Severity: bug — Status: open

- Axis: general
- Location: tests/test-app-end-to-end-tests/go-back-page-tests.cs:73

Violation. The new route wait can be satisfied by the page being left, so the Go Back test can still fail on timing. Navigate checks the URL and then current-render-mode. The pages use per-page InteractiveAuto under a static router, so enhanced navigation changes the URL before the new content arrives. The old page still shows 'Server' (or 'WebAssembly'), and the check passes at once. The next click can then abandon a page before RouteState records it. The same gap exists at line 63, after the first Go Back click. The Design region's claim that the test 'waits for each destination to become interactive' is therefore not true.

Trigger (produced): a slow page response on a busy machine. Local CI failed in this test.

Evidence: one targeted Playwright script repeated the test's waits in Server mode against the published test app, because a full e2e run would not show which page satisfied the wait. With no added delay, 8 of 8 full runs passed, but in 5 of them at least one wait passed while the previous page's heading was still showing. With the /CounterPage and /GoBackPage responses delayed, the 50 ms run passed and the 150, 300 and 1000 ms runs failed: 'Go Back 2' landed on /ChangeRoutePage or / instead of /CounterPage.

Impact: an intermittent e2e failure that blocks local CI and the PR pipeline.

Fix: after the URL check, wait for something only the destination shows, such as its heading (ChangeRoutePage uses h3, the others h1), and only then check the render mode. Do the same for JavaScriptInteropPage after the first Go Back click. RouteState records a page asynchronously after it renders, so before each Go Back click also wait for the Route Stack list on GoBackPage to show the expected entries in order.

Recurrence: put this in one PageUtilities navigation helper that requires the destination heading, and check it once with a delayed route response.

## Evidence

- nav-menu.png
- server-side-persistence-test-page.png

## Reviewer summary

Round 3 found one new bug, M11, so the task needs another fix pass. This round covered the changes since round 2, which only touch the end-to-end tests and were made to fix the local CI failure.

The persistence half of the fix is correct. Both persistence tests now wait until both counters are saved before reloading. The Go Back half does not close its timing gap. After each link click the test checks the URL and then the render mode, but Blazor changes the URL before the new page arrives. The page being left still shows "Server", so the check can pass too early. The next click can then skip a page, and "Go Back 2" lands on the wrong one. Local CI failed in this same test, so it can fail there again when the machine is busy.

I confirmed this with one targeted browser check: a throwaway Playwright script that repeats the test's waits in Server mode against the already published test app. With no added delay, all 8 full runs passed, but the wait was satisfied by the old page in 5 of them. With the Counter and Go Back responses delayed, the 50 ms run passed and the 150, 300 and 1000 ms runs all failed at the second Go Back click. The delay was artificial. The cause of the original CI failure is still not proven, because its log does not name the failed assertion.

M1 to M7 remain fixed and M8 to M10 remain wontfix, since no product code changed. Both screenshots read correctly as pages. The older navigation screenshot still shows the page text from before the round 1 copy fix.

I ran no build, test suite or audit. The recorded results show a clean build, 19 end-to-end tests passed and an audit with 0 failures. They do not record a full local CI rerun after this fix. I updated the review section of work.md and left review/disposition.md as it was, so it still describes round 2. The test server is stopped and my temporary files are removed.

## Reviewer detail

fix pass needed for open findings M11
