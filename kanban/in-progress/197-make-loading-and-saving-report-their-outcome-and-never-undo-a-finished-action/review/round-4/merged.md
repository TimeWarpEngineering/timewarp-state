# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 747c9a665fb3242102579a96088986e3969a3afe..894df4126c44b4ce816655dc1f70cab550ecca50
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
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

Opportunity, fixed. Three behaviors could throw after next and roll back a finished action. Each now catches and logs its nested send or publish, with a test. The merge of master kept the catch in ActiveActionBehavior and put the new tracking token inside it.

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

### M11 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/test-app-end-to-end-tests/page-utilities.cs:87

Violation, fixed. The page being left could satisfy the Go Back test's route wait. WaitForDestinationAsync now checks the URL, then the destination's own exact heading, then the render mode. The test uses it after every link click and after both Go Back clicks. It also checks the Route Stack order before each Go Back click, and it delays the Counter and Go Back responses by 300 ms in Server mode. The new history check exposed a separate timing gap, recorded as M12.

### M12 — Severity: bug — Status: open

- Axis: general
- Location: tests/test-app-end-to-end-tests/go-back-page-tests.cs:53

Violation. The Go Back test still fails intermittently, because it leaves the home page before that page's Blazor circuit has started. ValidateGoBack calls GotoAsync('/') and clicks the Change Route link at once. The route history can then hold 'Change Route Page' under the home URL and no /ChangeRoutePage entry. The Route Stack check at line 80 requires that entry and times out after 5 seconds.

Trigger (produced): a busy machine, such as one running several walks at once.

Evidence: one targeted command ran only TestGoBack from the already built test assembly, six times against the published test app, because a single recorded pass cannot show an intermittent failure. Load average was about 80 to 100 on 24 cores. Two of six runs failed, both in Server mode at the first Route Stack check (called from line 58), and both received 'Change Route Page (http://localhost:17197/)' as the fourth entry. A throwaway Playwright script then compared two starts. Clicking at once gave the same wrong entry in 2 of 25 runs. Waiting first for the interactive navigation menu gave 0 of 25. This supports the cause but the sample is too small to prove it.

Likely mechanism (from reading the code, not traced): the circuit starts with the home URL, and PushRouteInfo reads NavigationManager.Uri before it awaits the document title, so a navigation during startup pairs the old URL with the new title.

Impact: an intermittent e2e failure that blocks local CI and the PR pipeline.

Fix: after GotoAsync('/') in ValidateGoBack, wait until the page is interactive before the first click. NavMenu already exposes this: its .container-fluid title contains 'RendererInfo.IsInteractive: True'. Home itself always shows Static, so its render mode text cannot be used. Do not drop the ChangeRoutePage entry from the history check to make it pass.

Recurrence: put the wait in a PageUtilities helper beside WaitForDestinationAsync, and repeat TestGoBack several times when validating, not once.

## Evidence

- nav-menu.png
- server-side-persistence-test-page.png

## Reviewer summary

Round 4 found one new bug, M12, so the task needs another fix pass. The M11 fix is correct, and the merge of master keeps both sides' changes. The Go Back browser test still fails some of the time on a busy machine, for a different reason.

M12: the test opens the home page and clicks away at once, before the home page's Blazor circuit has started. The route history can then record "Change Route Page" under the home URL and never record /ChangeRoutePage. The history check added for M11 expects that entry, so it times out.

I ran only TestGoBack six times against the already published app, with the machine's load average at about 80 to 100 on 24 cores. It failed 2 of 6 runs, both with that same wrong entry. I then ran a short throwaway browser script to test the cause. Clicking at once gave the wrong entry in 2 of 25 runs. Waiting for the navigation menu to become interactive first gave 0 of 25. That supports the suggested fix, but the sample is too small to prove it.

The published app was built before the merge of master. The merge changed only action tracking in product code, so I do not expect it to affect this result.

M1 to M7 and M11 are fixed. M8 to M10 stay wontfix. The branch is behind origin/master, but a trial merge showed no conflicts. Both screenshots read correctly as pages.

I did not run the build, the full test suites or the audit. The recorded results cover the changed files: a clean build, 19 end-to-end tests passed before the merge, 12 action tracking tests passed after it, and an audit with 0 failures. They do not record a full local CI run after the merge.

Possible follow-up outside this task: a user who clicks a link just as the page loads can lose that page from the Go Back history. That product behavior was there before this task.

I updated the review section of work.md. review/disposition.md still describes round 2. The test servers are stopped and my temporary files are removed.

## Reviewer detail

fix pass needed for open findings M12
