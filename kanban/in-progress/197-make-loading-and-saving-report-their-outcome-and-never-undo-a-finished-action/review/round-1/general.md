# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0d1fb9130e78d2e8c852654d9ddf408a814cfb45..a2493b824ac3632274ecd250a52f79951bcb17e4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-state-plus/features/persistence/load-persistent-state-request.cs:77

Violation. Reloading a live state can lose a finished action from both memory and storage. Trigger (produced): a page calls the generated Load(), as samples/05-persistence Home.razor:46-48 does, and an action on that state finishes while the read is pending. Begin() replaces the known outcome with a StorageNotAvailable slot, so PersistentStatePostProcessor skips the save without a log line. Actions do not wait for a reload, because FindInitializationTask returns the original, already completed task. Line 83 then commits the older stored value over the action's result. Before this change the save still ran, so storage kept the new value. A reload whose read fails also turns saving off for the rest of that lifetime, although the earlier load succeeded. Impact: this breaks the task's own rule that a finished action is never undone. Fix: keep the previous entry until the new load completes and publish the new entry then (no entry still means the first load has not finished). Commit the loaded state only if the live state is still the instance seen when the read began; Store.TryRollback already does that compare. Do not let a failed reload replace a usable outcome. Recurrence: add a persistence-tests.cs case that calls Load() with a pending read, runs an increment, releases the read, and checks both the live count and the stored text.

### M2 — Severity: bug — Status: open

- Location: tests/test-app-end-to-end-tests/render-control.sh:1

Violation. The test that replaces the two deleted render pages is never run. The card says to point a test at sample 06. This is a shell script that needs playwright-cli and a sample host someone started by hand. Nothing in scripts/, tools/dev-cli or .github/workflows refers to it, and `dev e2e` only starts scripts/e2e.cs. Trigger (produced): any later change that breaks ShouldRender or RegisterRenderTrigger in the browser passes CI. Impact: RR-consumers-04 is ticked, but CI has no browser coverage of render decisions. Fix: move the same assertions into a test that `dev e2e` runs, with sample 06 hosted by scripts/e2e.cs, and delete the script. Recurrence: the e2e stage of the PR pipeline runs it on every PR.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-state-plus/features/persistence/pipeline/persistent-state-post-processor.cs:81

Opportunity. A finished action goes unsaved when the caller's token is cancelled. Trigger (produced): the caller cancels after the handler finishes but before or during the write; generated action methods link an external token. Line 81 then returns with no log, or the storage write is cancelled and logged as an error. The action still reports success and memory stays ahead of storage until the next action on that state, so a reload loses the change. The check exists to avoid saving after the state was removed, but the linked token cannot tell removal from caller cancellation. It also misses removal when UseStateTransactionBehavior is false: Store.GetState at line 101 would then recreate the state and write its defaults over the stored value. No org host sets that option, so that part is constructed. Fix: keep the lifetime token on PersistenceLoads.Entry, skip the save only when that token is cancelled, and write with CancellationToken.None. Recurrence: add a test that cancels the caller's token as the handler returns and expects the write to happen.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-state-plus/features/timers/multi-timer-post-processor.cs:49

Opportunity. Shipped behaviors do not follow the rule this change writes in assembly-marker.cs: work after next must not throw. MultiTimerPostProcessor sends ResetTimersOnActivity with the caller's token after next. If that token is cancelled once the handler has finished, or if RethrowHandlerExceptions is on and the reset fails, the exception reaches StateTransactionBehavior and rolls back the finished action. ActiveActionBehavior's CompleteProcessing send in its finally block has the same exposure to a rethrown failure. The test app's PostPipelineNotificationRequestPostProcessor publishes after next with no catch, so a throwing notification handler undoes the action. Impact: RR-x-02 remains for these three paths, and hosts copy the test app's pattern. Fix: catch and log around the work after next in each one, without hiding an exception from next itself. Recurrence: add one test per behavior where the nested send or publish throws and the response is still returned.

### M5 — Severity: suggestion — Status: open

- Location: source/timewarp-state-plus/features/persistence/services/persistence-service.cs:77

Opportunity. Every exception from a storage read is treated as prerender and logged only at Debug. Trigger (produced): the browser blocks storage (Blazored.LocalStorage has its own message for this, 'Unable to access the browser storage'), or a JS interop call times out or disconnects on an interactive circuit. The outcome is StorageNotAvailable, so saving is off for the rest of that state's lifetime and nothing visible says so. Before this change the store logged the same fault as an error. The card asks for silence only for prerender. Fix: keep Debug for the InvalidOperationException that prerender raises, and log a warning for any other exception that says the state will not be saved. The outcome can stay StorageNotAvailable. Recurrence: add a PersistenceService test with a storage double that throws each kind and checks the log level.

### M6 — Severity: suggestion — Status: open

- Location: documentation/topics/persistence.md:80

Opportunity, documentation drift. The persistence topic still says a payload that does not bind throws JsonException. It is now logged as an error, the state keeps its initial values, and the raw text is copied to the full key plus `.unreadable` before the first save. The topic also does not say that the first action waits for the load, that nothing is saved when storage could not be read, or that a failed save is logged and leaves the action in place. Impact: a host developer who finds a `.unreadable` key, or a state that never saves, has no page that explains it. Fix: correct that sentence and add a short section on the four load outcomes and what the save does for each. Mention that IPersistenceService.LoadState now returns PersistenceLoadResult. The line number is approximate; the sentence is in the 'JSON and keys' section.

### M7 — Severity: nit — Status: open

- Location: tests/test-app/test-app-client/pages/ServerSidePersistenceTestPage.razor:94

Opportunity. The page's instructions contradict the page. The Assert text says `Current Render Mode` == Wasm, but the screenshot shows RendererInfo.Name: Server and InteractiveServerRenderMode, and the new end-to-end test expects Server. The Act text above it also has a stray backtick after BlueState. The copy is older than this change, but this task chose to keep the page and test it. Trigger (produced): anyone who follows the steps by hand records a failure on a working page. Fix: say the render mode is Server and remove the stray backtick.

## Reviewer notes

I reviewed the whole diff against the task and the goal restatement, and traced the code it reaches: the store entry and its lifetime token, the initialization and transaction behaviors, the load handler, the save behavior, the render loop, the generated Load() method, the other behaviors that work after next, the tests, the CI entry points and the persistence topic.

What holds: the first dispatch creates the state and waits for its load before the transaction clones it. Removal during that wait cancels the action. An unavailable read causes no save. Unreadable text is backed up before the primary key is written, and a failed backup leaves the original in place for a retry. Render checks and renders are caught per subscriber. The unreachable catch is gone and the rule is in the Design region. The changed existing tests follow the new contract and were not weakened. The real-store tests cover removal during a load, a failed initialization, and an equal-data clone through the zero increment. Each of the six kept pages has a browser test.

What does not hold: a reload through Load() can lose a finished action (M1), and the render check for sample 06 is run by nothing (M2). Smaller gaps are saves skipped on caller cancellation (M3), shipped behaviors that break the new rule (M4), real storage failures hidden at Debug (M5), and a stale persistence topic (M6).

Screenshot: the navigation reads cleanly after the two render links were removed, the groups are intact, and the active link, page title and content agree. The page's Assert text names the wrong render mode (M7).

The recorded Results cover the build and audit and say plainly that the Fixie and MSTest runs are left to CI. I ran no gates and no targeted command.
