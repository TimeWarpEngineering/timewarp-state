# Review round 6 — general

Written by the host from review/round-6/verdict.json.

- Scope reviewed: 1c3b68ffe60c304b6798b34dd24e826e0c568760..74fe3bc811963b441cdf777358ff75d944da96d8
- Round: 6
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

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

Opportunity, fixed. Three behaviors could throw after next and roll back a finished action. Each now catches and logs its nested send or publish, with a test. Unchanged since round 4.

### M5 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Opportunity, fixed. Real storage failures were logged only at Debug. They now log a warning, and only the prerender case stays at Debug. Unchanged since round 2.

### M6 — Severity: suggestion — Status: fixed

- Location: documentation/topics/persistence.md:70

Opportunity, documentation drift, fixed. The persistence topic now explains the four load outcomes, the backup key and the save rules. Unchanged since round 2.

### M7 — Severity: nit — Status: fixed

- Location: tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:94

Opportunity, fixed. The page copy contradicted the page. It now says the current render mode is Server, which matches server-side-persistence-test-page.png. Unchanged since round 2.

### M8 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, constructed. A reload can still overwrite an action whose async handler was already running when the reload began. Trigger (constructed): a persistent state with an async handler, and Load() called while that handler is awaiting; no org repo has both. Impact: the older stored value replaces the result in memory. Fix: count running and finished actions per state type and skip the commit when one ran during the read. Recurrence: a persistence-tests.cs case with an async handler running when Load() starts. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M9 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Violation, constructed. The prerender filter misses the message ASP.NET Core uses when a host has no interactive server components. Trigger (constructed): a host with only AddInteractiveWebAssemblyComponents that prerenders a persistent state; no org host does this. Impact: one misleading warning per persistent state on each prerender. Fix: also match 'static rendering'. Recurrence: add that message to Warn_On_Storage_Failure_But_Only_Debug_On_Prerender. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M10 — Severity: nit — Status: wontfix

- Location: tests/test-app/test-app-client/features/event-stream/pipeline/event-stream-behavior.cs:38

Violation, constructed. The test app's EventStreamBehavior sends its 'Completed' event after next with no catch, against the rule in assembly-marker.cs. Trigger (constructed): RethrowHandlerExceptions with a failing AddEvent, or EventStreamState removed during that send; the test app sets up neither. Impact: the outer action would be rolled back. Fix: catch and log around the second AddEventToStream call. Recurrence: a test like Return_The_Response_When_Publishing_Fails. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M11 — Severity: bug — Status: fixed

- Location: tests/test-app-end-to-end-tests/page-utilities.cs:93

Violation, fixed. The page being left could satisfy the Go Back test's route wait. WaitForDestinationAsync checks the URL, then the destination's own exact heading, then the render mode, and the test checks the Route Stack before each Go Back click. Unchanged since round 4.

### M12 — Severity: bug — Status: fixed

- Location: tests/test-app-end-to-end-tests/go-back-page-tests.cs:55

Violation, fixed. The Go Back test left the home page before its Blazor circuit had started, so the route history could miss /ChangeRoutePage. ValidateGoBack now waits for the interactive navigation menu before the first click, and the history check still requires /ChangeRoutePage. Unchanged since round 5, when 15 of 15 targeted runs passed on a busy machine.

## Reviewer notes

Reviewed the delta since round 5 (54624f6e to 74fe3bc8): Workers = 4 and one Design line in tests/test-app-end-to-end-tests/AssemblyInfo.cs, plus the task notes. No product code changed.

The change is not a weakened check. All tests still run, method-level parallelism stays, and every assertion and timeout is the same. No MSTest worker setting in the runsettings files overrides the limit; the 24 workers listed there are for NUnit, which this project does not use. The new Design line gives the reason for the limit.

The cause is an inference. The CI output does not name the failed assertions, and work.md says contention is not proven. TestCacheableWeather allows 10 seconds for a cold WebAssembly start and WasmWeatherFetchesRows allows 30, so I checked whether they fail on a busy machine without the rest of the suite.

Targeted command: dotnet vstest with --Tests:WasmWeatherFetchesRows,TestCacheableWeather, repeated ten times against the published test app, because one recorded pass cannot settle an intermittent failure. All ten runs passed at a load average of 64 to 90 on 24 cores. This does not reproduce the full suite at four workers; the recorded full run (19 passed) and the host's next local CI run cover that.

The goal restatement still matches the task, so no misread is recorded. The recorded results cover the change. A trial merge with origin/master has no conflicts.

Both screenshots were judged as pages. Titles match the content, the current page is highlighted in the menu, and the removed render test links are gone. The body of nav-menu.png predates the M7 copy fix, but it is evidence for the menu, which is unchanged.

Conclusion: no new findings, and nothing is open.
