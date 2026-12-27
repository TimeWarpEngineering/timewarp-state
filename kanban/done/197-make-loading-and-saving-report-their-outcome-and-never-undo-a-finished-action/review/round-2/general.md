# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a2493b824ac3632274ecd250a52f79951bcb17e4..30d119a056c80bb12c0bb3492b52693573bc974b
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, fixed. Reloading a live state could lose a finished action from memory and storage. The handler now publishes the load result only after the read ends, so an action during a reload still sees the previous result and saves. TryRollback commits the loaded state only if the live instance is the one seen when the read began. PersistenceLoads.Publish keeps a usable result when a reload finds storage unavailable. Keep_An_Increment_While_Reloading and Keep_Saving_After_A_Failed_Reload cover both cases. A narrower leftover case is recorded as M8.

### M2 — Severity: bug — Status: fixed

- Location: tests/test-app-end-to-end-tests/client-page-tests.cs:15

Violation, fixed. No pipeline ran the sample 06 render check. The shell script is deleted and its assertions are now the MSTest method RenderControlFiltersUnchangedTextAndUnrelatedBeats. scripts/e2e.cs builds sample 06, hosts it on a second loopback port and passes the URL to the tests. The e2e stage of the PR pipeline therefore runs it. The recorded local run passed 19 tests with 0 skipped.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:82

Opportunity, fixed. A finished action went unsaved when the caller's token was cancelled. The save now checks the state's lifetime token stored on the load entry and writes with CancellationToken.None. Save_A_Finished_Action_Despite_Caller_Cancellation covers it.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:51

Opportunity, fixed. Three behaviors could throw after next and roll back a finished action. MultiTimerPostProcessor, ActiveActionBehavior and the test app's PostPipelineNotificationRequestPostProcessor now catch and log their nested send or publish. An exception from next itself still propagates. Each has a test where the nested call throws and the response is still returned.

### M5 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Opportunity, fixed. Real storage failures were logged only at Debug. Only an InvalidOperationException whose message names prerendering or static rendering stays at Debug. Every other read failure logs a warning that changes will not be saved. Warn_On_Storage_Failure_But_Only_Debug_On_Prerender checks the levels. The server log from the implementer's e2e run, at Warning level, has no storage warning from prerendering.

### M6 — Severity: suggestion — Status: fixed

- Location: documentation/topics/persistence.md:70

Opportunity, documentation drift, fixed. The stale JsonException sentence is gone. A new section explains the four load outcomes, what the save does for each, the .unreadable backup key, the wait before the first action, and what happens when a save fails. It names PersistenceLoadResult as the LoadState return type.

### M7 — Severity: nit — Status: fixed

- Location: tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:94

Opportunity, fixed. The page copy contradicted the page. The Assert text now says the current render mode is Server, and the stray backtick is removed. The new screenshot shows both corrections next to RendererInfo.Name: Server.

### M8 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:83

Violation, constructed. A reload can still overwrite an action that was already running when the reload began. Trigger (constructed): a persistent state has an async handler, and Load() is called while that handler is awaiting. The transaction has already committed the action's clone, so the reload captures that instance. The handler then changes the same instance in place, TryRollback still matches it, and the older stored value replaces the result in memory. No org repo has this: the persistent states in timewarp-state, timewarp-architecture and timewarp-dev-tools-app have synchronous handlers, and only sample 05 and the tests call Load(). Impact: the sentence at the end of 'Load outcomes and saving' in documentation/topics/persistence.md, that a reload cannot replace a snapshot an action changed during the read, is too strong for this case. Fix: have the persistence behavior count running and finished actions per state type in PersistenceLoads, and skip the commit when an action ran during the read. Recurrence: a persistence-tests.cs case with an async handler that is running when Load() starts. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M9 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:75

Violation, constructed. The prerender filter misses the message ASP.NET Core uses when a host has no interactive server components. That text says 'server-side static rendering' and 'Statically-rendered components' with a hyphen, so neither 'statically rendered' nor 'prerender' matches. Trigger (constructed): a host calls AddRazorComponents with only AddInteractiveWebAssemblyComponents and prerenders a persistent state. Every org host found also calls AddInteractiveServerComponents, whose message does match. Impact: one misleading warning per persistent state on each prerender; the outcome is still correct. Fix: also match 'static rendering'. Recurrence: add that message to Warn_On_Storage_Failure_But_Only_Debug_On_Prerender. Rationale for wontfix: constructed trigger, recorded once, does not block.

### M10 — Severity: nit — Status: wontfix

- Location: tests/test-app/test-app-client/features/event-stream/pipeline/event-stream-behavior.cs:38

Violation, constructed. The test app's EventStreamBehavior sends its 'Completed' event after next with no catch, which breaks the rule in assembly-marker.cs that work after next must not throw. Trigger (constructed): the nested send throws only if the host sets RethrowHandlerExceptions and AddEvent fails, or if EventStreamState is removed while that send waits for initialization. The test app does not set the option, and no other org repo has this behavior. Impact: the outer action would be rolled back. Fix: catch and log around the second AddEventToStream call. Recurrence: a test like Return_The_Response_When_Publishing_Fails. Rationale for wontfix: constructed trigger, recorded once, does not block.

## Reviewer notes

I reviewed the fix delta 68e3626c..30d119a0 against the seven round 1 findings, the task and the goal restatement. I read the load handler, the shared load results, the save behavior, the storage service, the store and the transaction behavior together, because the reload fix depends on how they interact. I also read the e2e host changes, the new tests, the persistence topic and the retained page's copy.

All seven findings are resolved in the code, and each behavior fix has a test. The e2e runner starts sample 06 on its own port, and I found no leftover server process from the implementer's run. The restatement still matches the task, so there is no misread to record.

Three leftover cases are nits with constructed triggers, marked wontfix. I checked the other org repos for persistent states, Load() callers and Razor component hosts before classifying them.

The server persistence screenshot reads correctly as a page: the title, the Server render mode, the restored counts 6 and 5, and the instructions agree. The navigation screenshot shows the two render demo links removed. It was taken before the copy fix, so its page body still shows the old Wasm text; the newer screenshot replaces it for that.

The recorded Results cover the change. The Fixie tests are recorded as compiled only, with execution left to CI.
