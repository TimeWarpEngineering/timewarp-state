# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a2493b824ac3632274ecd250a52f79951bcb17e4..30d119a056c80bb12c0bb3492b52693573bc974b
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, fixed. Reloading a live state could lose a finished action from memory and storage. The handler now publishes the load result only after the read ends, so an action during a reload still sees the previous result and saves. TryRollback commits the loaded state only if the live instance is the one seen when the read began. PersistenceLoads.Publish keeps a usable result when a reload finds storage unavailable. Keep_An_Increment_While_Reloading and Keep_Saving_After_A_Failed_Reload cover both cases. A narrower leftover case is recorded as M8.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/test-app-end-to-end-tests/client-page-tests.cs:15

Violation, fixed. No pipeline ran the sample 06 render check. The shell script is deleted and its assertions are now the MSTest method RenderControlFiltersUnchangedTextAndUnrelatedBeats. scripts/e2e.cs builds sample 06, hosts it on a second loopback port and passes the URL to the tests. The e2e stage of the PR pipeline therefore runs it. The recorded local run passed 19 tests with 0 skipped.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:82

Opportunity, fixed. A finished action went unsaved when the caller's token was cancelled. The save now checks the state's lifetime token stored on the load entry and writes with CancellationToken.None. Save_A_Finished_Action_Despite_Caller_Cancellation covers it.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:51

Opportunity, fixed. Three behaviors could throw after next and roll back a finished action. MultiTimerPostProcessor, ActiveActionBehavior and the test app's PostPipelineNotificationRequestPostProcessor now catch and log their nested send or publish. An exception from next itself still propagates. Each has a test where the nested call throws and the response is still returned.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Opportunity, fixed. Real storage failures were logged only at Debug. Only an InvalidOperationException whose message names prerendering or static rendering stays at Debug. Every other read failure logs a warning that changes will not be saved. Warn_On_Storage_Failure_But_Only_Debug_On_Prerender checks the levels. The server log from the implementer's e2e run, at Warning level, has no storage warning from prerendering.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/persistence.md:70

Opportunity, documentation drift, fixed. The stale JsonException sentence is gone. A new section explains the four load outcomes, what the save does for each, the .unreadable backup key, the wait before the first action, and what happens when a save fails. It names PersistenceLoadResult as the LoadState return type.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:94

Opportunity, fixed. The page copy contradicted the page. The Assert text now says the current render mode is Server, and the stray backtick is removed. The new screenshot shows both corrections next to RendererInfo.Name: Server.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, constructed. A reload can still overwrite an action that was already running when the reload began. Trigger (constructed): a persistent state has an async handler, and Load() is called while that handler is awaiting. The transaction has already committed the action's clone, so the reload captures that instance. The handler then changes the same instance in place, TryRollback still matches it, and the older stored value replaces the result in memory. No org repo has this: the persistent states in timewarp-state, timewarp-architecture and timewarp-dev-tools-app have synchronous handlers, and only sample 05 and the tests call Load(). Impact: the sentence at the end of 'Load outcomes and saving' in documentation/topics/persistence.md, that a reload cannot replace a snapshot an action changed during the read, is too strong for this case. Fix: have the persistence behavior count running and finished actions per state type in PersistenceLoads, and skip the commit when an action ran during the read. Recurrence: a persistence-tests.cs case with an async handler that is running when Load() starts. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M9 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Violation, constructed. The prerender filter misses the message ASP.NET Core uses when a host has no interactive server components. That text says 'server-side static rendering' and 'Statically-rendered components' with a hyphen, so neither 'statically rendered' nor 'prerender' matches. Trigger (constructed): a host calls AddRazorComponents with only AddInteractiveWebAssemblyComponents and prerenders a persistent state. Every org host found also calls AddInteractiveServerComponents, whose message does match. Impact: one misleading warning per persistent state on each prerender; the outcome is still correct. Fix: also match 'static rendering'. Recurrence: add that message to Warn_On_Storage_Failure_But_Only_Debug_On_Prerender. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M10 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/test-app/test-app-client/features/event-stream/pipeline/event-stream-behavior.cs:38

Violation, constructed. The test app's EventStreamBehavior sends its 'Completed' event after next with no catch, which breaks the rule in assembly-marker.cs that work after next must not throw. Trigger (constructed): the nested send throws only if the host sets RethrowHandlerExceptions and AddEvent fails, or if EventStreamState is removed while that send waits for initialization. The test app does not set the option, and no other org repo has this behavior. Impact: the outer action would be rolled back. Fix: catch and log around the second AddEventToStream call. Recurrence: a test like Return_The_Response_When_Publishing_Fails. Rationale for wontfix: constructed trigger, recorded once, does not block.

## Evidence

- nav-menu.png
- server-side-persistence-test-page.png

## Reviewer summary

Round 2 reviewed the fix delta 68e3626c..30d119a0 for task 197. All seven round 1 findings are fixed, and no finding is open.

A reload now keeps the last usable load result, and it no longer overwrites an action that started after the reload began. Saves ignore caller cancellation and stop only when the state's lifetime ends. The sample 06 render checks now run inside `dev e2e`. Timer reset, action tracking and notification failures no longer undo a finished action. The documentation and the test page copy are corrected.

I recorded three new nits, M8 to M10, as wontfix because no org repo has the setup that triggers them. M8 is the one to remember. If an async handler is already running when Load() is called, the reload can still replace its result with the older stored value. One sentence in documentation/topics/persistence.md promises more than that. Org persistent states have only synchronous handlers today, so nothing hits it.

I ran no build, test or audit, and no targeted check. The conclusions come from reading the code and the recorded Results. Those record a clean build, 19 end-to-end tests passed and an audit with 0 failures. The Fixie tests, including the new ones for M1, M3, M4 and M5, were only compiled locally, so CI is their first run. The branch was 10 commits behind master when I checked.

I opened both screenshots. I updated the review section of work.md and wrote review/disposition.md (accepted-exceptions). No product files changed.
