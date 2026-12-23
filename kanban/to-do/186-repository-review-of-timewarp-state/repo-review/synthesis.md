# Synthesis

- Author: claude-opus-5-6 / 346195c3-27b9-49da-86c5-254ad8a1accc, one session, no delegated reviewers
- Snapshot: `3f8af2846`, read in the source checkout. No build, test or audit was run. One scratch program was run (see Targeted check).
- Input: `findings.md`, all nine boundary files, and the code where findings from different boundaries meet.
- Paths are relative to the source checkout. `core/` stands for `source/timewarp-state/`, `plus/` for `source/timewarp-state-plus/`, `blazor/` for `source/timewarp-state-blazor/`,
  `telemetry/` for `source/timewarp-state-telemetry/`. `web-spa/` stands for `source/container-apps/web/projects/web-spa/` in `timewarp-architecture`.

The nine boundaries raised 113 findings. Nine of them are merged into five findings that span boundaries, and three more spanning findings are new. That leaves 112 open findings for the challenge.

Most of the serious faults have one origin: what happens to a state outside the normal path of one action. The normal path is sound. Removing a state, loading it from storage, and failing after the handler has finished are not.

## Findings that span boundaries

A finding is merged only when the spanning finding carries its whole claim and one fix ends both. Findings that share a cause but need their own fix stay open and are grouped under Fix together.

### RR-x-01

**Violation. Asking the store for a state that was removed creates it again, and three callers do that by accident.**

- Merges: RR-core-02, RR-channel-03. The persistence case is new.
- Location: `core/store/store.cs:125-181,210-230`; `core/features/pipeline/state-transaction-behavior.cs:132,141`;
  `telemetry/state-snapshot-recorder.cs:122`; `plus/features/persistence/pipeline/persistent-state-post-processor.cs:84`
- Trigger (produced): `Store.Reset()` or `RemoveState` while an action on that state runs, or an action that resets the store. `timewarp-architecture` and the test app both have a reset action.
- Evidence: `IStore.GetState` creates a missing state, runs `Initialize` and publishes `StateInitializedNotification`. `IStore` has no read that leaves a missing state missing.

| Caller | What it wants | What happens after a removal |
|--------|---------------|------------------------------|
| Rollback in the transaction behavior | To know whether its clone is still live | The failed action re-creates the state. The log blames a concurrent action |
| Telemetry, with snapshots on | The state's JSON | An action that resets the store gets its own state back. The viewer is never told that states were removed |
| Persistence save | The state to write | The new state has its initial values, and they are written over the stored entry. The load that the new state starts was sent first, so memory gets the old values and storage keeps the initial ones until the next action saves |

- The rollback has a second fault. It compares and then replaces in two steps with no lock, so an action that commits between them is overwritten. `SetState` can also put back a state that was removed after its lookup.
- The persistence case needs the removal to happen while an action on a `[PersistentState]` state runs. It was read in the code, not run.
- Fix: add two store operations. One finds a state and returns null when there is none. The other replaces the live instance only if it is still the expected one, under the per-type lock. Rollback uses the second. Telemetry and persistence use the first; telemetry
  records a removal, and persistence skips the save.
- Recurrence: run the rollback, telemetry and persistence tests against the real `Store` with a removal in the middle (RR-x-07).

### RR-x-02

**Violation. Work that runs after a successful handler can undo what the handler did.**

- Merges: RR-blazor-05 (constructed), RR-plus-07 (produced by a failure)
- Location: `core/features/pipeline/state-transaction-behavior.cs:112-141`; `core/subscriptions.cs:102-126`;
  `blazor/features/render-subscriptions/render-subscriptions-post-processor.cs:55-80`;
  `plus/features/persistence/pipeline/persistent-state-post-processor.cs:75,96-122,163`
- Trigger (produced): browser storage is full or disabled, or the circuit drops during the save. A component whose render check throws gives the same result; no failing check was found.
- Evidence: the transaction is at order 300 and wraps everything after it. Rendering is at 400 and the save is at 520 or 540. Both do their work after the handler returns, and both let an exception reach the transaction, which restores the old state.
- Impact:
  - The user's change disappears although the handler succeeded.
  - When a render check throws, later subscribers are not asked to render, and earlier ones may already show the state that was undone.
  - When the save throws, no subscriber is asked to render at all, because the save is inside the render step.
- Intent checked: the Design region in `core/assembly-marker.cs:18-22` says that host behaviors run inside the State pipeline. Nothing says that a failure there should undo the action. `TrackEventBehavior` in `web-spa/` already catches its own failure for this reason.
- Fix: catch and log in both places. The render loop catches per subscriber and treats that component as needing a render. The save catches around the write. Then state the rule for host behaviors in the Design region: work after `next` must not throw.
- Not proposed: making the transaction ignore exceptions that come after the handler. It would protect the state, but a failed save would still skip the render.
- Recurrence: one test with a throwing storage service, and one with three subscribers where the second throws. Both expect the new state and a render.

### RR-x-03

**Violation. When a state is loaded from storage, nothing announces the change.**

- Merges: RR-channel-02, RR-plus-14
- Location: `plus/features/persistence/load-persistent-state-request.cs:23,61-66`; `telemetry/initialized-state-snapshot-handler.cs:47-66`;
  `telemetry/state-snapshot-recorder.cs:59-67`
- Trigger (produced): a `[PersistentState]` state with stored data that a component reads before the load finishes.
- Evidence: rendering and telemetry both react to an `IAction`. The load is a plain `IRequest` that calls `Store.SetState`, so neither sees it.
- Impact:
  - A component keeps showing the initial values. The test app, sample 05 and `timewarp-architecture` each wait by hand.
  - The viewer credits everything that came from storage to the next action.
- The load cannot become an action, because an action must be nested in the state it changes. The Design region of the load request gives the related reason: a generated handler was never linked.
- Fix: publish a notification after the load has set the state, next to the existing `StateInitializedNotification`. The Blazor package re-renders on it and telemetry records a snapshot. Then delete the waits that exist only for display.
- Recurrence: a component test that shows a stored value without waiting, and a telemetry test that expects the next action's diff to contain only its own change.
- Related and not included: notification handlers in `timewarp-architecture` change `NotificationState` in place and re-render by hand. Telemetry does not see those changes either.

### RR-x-04

**Violation. The save does not know that the load failed or was not possible.**

- Merges: RR-core-04, RR-plus-02
- Location: `core/store/store.cs:164-178`; `core/features/state-initialization/state-initialization-pre-processor.cs:8-9,63-67`;
  `plus/features/persistence/services/persistence-service.cs:52-101`;
  `plus/features/persistence/state-initialized-notification-handler.cs:34-46`;
  `plus/features/persistence/pipeline/persistent-state-post-processor.cs:75-122`
- Trigger (produced), two cases:
  - The stored JSON no longer fits the state after a release.
  - A `[PersistentState]` state is read during prerender, where browser storage cannot be reached.
- Evidence: the load can end in four ways: loaded, nothing stored, storage not available, or unreadable. The caller sees only a state, null or an exception, and `store.cs:164-178` logs the exception and lets the initialization task succeed. The Design region of the pre-processor says that
  it rethrows this failure. With the real store it never can.
- Impact:
  - Unreadable JSON: the next action runs on the initial values, and the save writes them over the entry that could not be read.
  - Prerender: every such page logs an error, and an action sent during prerender is undone because its save throws.
- Fix: return the outcome as a closed enum and let the save read it.
  - Not available: no error and no save.
  - Unreadable: log an error and copy the raw text to a second key before the first save. Nothing is lost, and saving still works.
  - The pre-processor keeps going in both cases, so its unreachable catch and that Design sentence can go. This is option (b) of RR-core-04. Option (a), failing the action, would break every prerendered page.
- Correction to RR-plus-02: a second load on the first interactive use is not needed. See Corrections.
- Recurrence: an exhaustive switch over the enum, and a test with the real store and an entry that cannot be parsed.

### RR-x-05

**Opportunity. No check ever starts a sample, and two start-up faults got through.**

- Merges: RR-consumers-03
- Location: `tools/dev-cli/endpoints/verify-samples-command.cs:27,79-85,113-119`; `samples/07-console/sample-07-console/program.cs:31`;
  `samples/09-declared-actions/sample-09-console/program.cs:43`
- Evidence: the command builds every sample and publishes one. It runs none.
  - Samples 02 and 03 should fail at startup in Development (RR-plus-01).
  - Sample 00 server does not respond to clicks in Production (RR-consumers-02).
  - Samples 07 and 09 check their own result and return an exit code that nobody reads.
- Impact: samples are what new users and agents copy, and a sample that compiles but does not work passes.
- Fix, smallest first: run 07 and 09 and use their exit code. Start each server sample in Production and request the page and `blazor.web.js`. Open the WebAssembly samples in the browser that the end-to-end stage already installs.
- Do this with RR-delivery-07, which is about missing samples in the same command, and after the two sample faults are fixed.
- Recurrence: the runs themselves.

### RR-x-06

**Violation, constructed. After a reset, the store can get the old `RouteState` object back.**

- Location: `plus/extensions/service-collection-extensions.cs:25`; `core/store/store.cs:148`;
  `source/timewarp-state-source-generator/emitters/dispatch-method-emitter.cs:74-83`
- Trigger (constructed): a host calls `AddTimeWarpStateRouting()`, reads `RouteState`, and resets the store before any routing action has run.
- Evidence: every other state is registered as transient. `RouteState` is scoped, so the container returns the same object after a removal. If no action had replaced it, the removal cancelled that object. Each generated method passes the state's own token, so the next call carries a
  cancelled one, and `PushRouteInfo` hands it to JavaScript calls.
- Why it matters more later: RR-core-03 asks the store to dispose a state when it is removed. The container would then hand back a disposed `RouteState` after every reset, and reading its token throws. Fix this one first.
- Fix: register `RouteState` as transient. `RouteStackLocationReconciler` stays scoped.
- Recurrence: a test that no state type is registered as scoped, and one that resets the store and then changes the route.
- This answers the "Scoped `RouteState`" question that the `plus` file left open. Read, not run.

### RR-x-07

**Opportunity. Test the store's lifetime rules with the real store.**

- Location: `tests/timewarp-state-tests/pipeline/state-transaction-behavior-fakes.cs:20-43`;
  `tests/timewarp-state-tests/pipeline/state-initialization-pre-processor-tests.cs:63-87`; `tests/timewarp-state-telemetry-tests/recording-store.cs`;
  `tests/client-integration-tests/infrastructure/`
- Evidence: five findings were missed for the same reason. The fake stores always hold a state, and removing or resetting does nothing.

| Finding | What the test double hides |
|---------|----------------------------|
| RR-core-01 | The test cancels a removed instance but sends no action |
| RR-x-01 | The fakes never lose a state, so `GetState` never re-creates one |
| RR-x-04 | A fake store returns a faulted task that the real store never returns |
| RR-channel-01 | Telemetry is tested without the transaction, on a state that keeps its `Guid` |

  RR-x-01 stands for two of the five, because it merges RR-core-02 and RR-channel-03.
- A host with the real pipeline already exists in `tests/client-integration-tests/`. Its Design region says that persistence is inert there, because no storage is registered, and the test app client does not reference telemetry.
- Fix: register an in-memory storage double in that host and add telemetry to its pipeline. Behaviors are woven at compile time, so telemetry needs a reference in the project that generates the mediator. Put the tests named by the findings above there. Keep the fakes for tests that only
  count calls.
- Recurrence: the host. A fake `IStore` whose `RemoveState` does nothing should not be used for a lifetime test.

### RR-x-08

**Opportunity. Move code out of core that only Blazor or Plus uses.**

- Location: `core/features/persistence/`; `core/subscriptions.cs`; `core/components/i-timewarp-state-component.cs`; `core/event-ids.cs:36-40,55-69`;
  `core/timewarp-state.csproj:66`
- Evidence:

| In core | Used in `source/` by |
|---------|---------|
| `PersistentStateAttribute`, `PersistentStateMethod`, `IPersistenceService` | Plus and Policies. The generator and an analyzer look the attribute up by name. Its Design region says it is in core "so the pipeline can depend on it", and no core pipeline code does |
| `Subscriptions`, `ITimeWarpStateComponent` | Blazor only. Core registers `Subscriptions` in every host, console hosts included |
| 18 log event ids for JavaScript, rendering and components | Blazor only. They are the only core internals that Blazor uses |

- Impact: a project can put `[PersistentState]` on a state without referencing Plus. The generated `Load` then does not compile, which is the second shape of RR-generator-03.
- Fix: move the persistence types to Plus, and the subscriptions and event ids to Blazor. Keep the namespaces, so `timewarp-architecture`, which injects `Subscriptions` in five files, needs no source change. Then delete the `InternalsVisibleTo` grant to Blazor.
- Constraint: Policies uses the attribute and references only core. Settle RR-plus-16 first.
- This changes no behavior, and no rule forbids the current placement. It is an evidence gap for `Subscriptions`: no source says why it is in core.
- Recurrence: the package reference. Without Plus the attribute does not exist.

## Corrections

Reading the code across boundaries changed four proposed fixes. The findings themselves stand. The boundary files are frozen, so the challenge should use the text here.

| Finding | Proposed there | Why it does not work | Use instead |
|---------|----------------|----------------------|-------------|
| RR-channel-01 | `[JsonIgnore]` on `State<T>.Guid` | Persisted states restore the `Guid` through their constructor (`blue-state.cs:19-22`, `purple-state.cs:19-22`, both states in sample 05). With the attribute the loaded state gets an empty `Guid`. Two deserialization tests and the end-to-end persistence test expect the stored value | Leave the property out of snapshots only. Telemetry builds one copy of the JSON options with a modifier that skips it. The same copy caches type information, so RR-channel-13 is fixed too. A state that the host resolves with its own options needs a check |
| RR-plus-02 (now RR-x-04) | Load again on the first interactive use, then delete the workaround in `timewarp-architecture` | `IStore` is scoped. The interactive page gets its own store, which loads by itself. `ServerSidePersistenceTestPage.razor:23-34` relies on that. By reading, the hand-written load in `AuthenticationStateListener.razor:31-36` is therefore not needed today | Only stop the error and the failed save during prerender. Test the automatic load with that test page, which no test opens (RR-consumers-04) |
| RR-core-03 | Create states with `ActivatorUtilities` so the container does not track them | That skips the host's own registration, which `AddTimeWarpState` supports on purpose, and it can choose a different constructor. Several states have a second public constructor for JSON | Keep the container. Make the store dispose the live state on removal and at the end of its scope. `Dispose` is already safe to call twice. A small leak stays: the container holds each first instance until the scope ends |
| RR-plus-17 | Delete `theme/` as unused | Backlog task 110 plans to finish `ThemeState` | Leave `theme/` out of the deletion. The same task lists `TimerState` as unused and plans nothing for it |

Two smaller notes:

- RR-core-03 also needs `IsDisposed` kept out of the clone. The `clone` file found that the flag is copied, so a clone of a disposed state would never be disposed.
- RR-plus-12 says that RR-generator-04 is the same gap. It is not. RR-generator-04 is about which constructors are public, and RR-plus-12 is about parameter types. If the policy is deleted, the analyzer rule should also reject types that the container cannot supply.

## Decisions that remove other findings

Settle these first. Each one can make other fixes unnecessary.

| Decision | If accepted, these need no fix here | State of the evidence |
|----------|-------------------------------------|-----------------------|
| RR-channel-10: delete the packaged viewer | RR-channel-06, RR-inspector-01 to 11, and the Hosting and App parts of RR-channel-11, 15 and 16 | Checked again: `timewarp-architecture` pins the new packages and neither old one, and its tasks 595 and 597 are done. No open task here covers the deletion. Sample 04 and the exporter tests need a replacement first |
| RR-plus-17, timers part | RR-plus-09, RR-plus-10 | No org host uses timers |
| RR-plus-16: delete Policies | RR-plus-11, RR-plus-12 | Only two test projects here use it. Use outside the org is unknown |

RR-inspector-01 to 05 are also in the viewer that `timewarp-dev-tools` publishes. Deleting the copy here does not fix them there. That repository has its own review host, task 036, and this review files nothing there.

## Fix together

| Group | Findings | Order and reason |
|-------|----------|------------------|
| Store entry | RR-core-09, RR-core-01, RR-core-03, RR-x-01, RR-x-06, RR-plus-05 | RR-x-06 first. RR-core-09 gives the token, the lock and disposal one owner, and the others become small. RR-core-05 touches the same code but has its own fix |
| Persistence | RR-x-04, RR-x-03, RR-x-02, RR-plus-01, RR-plus-15 | They change the same four files. Sample 05 explains the old storage keys, so its text changes with RR-plus-15 |
| Render flags | RR-blazor-11, RR-blazor-02, RR-blazor-03, RR-blazor-04 | RR-blazor-11 is the one fix. The sample 06 page describes today's reasons and changes with it |
| Snapshot content | RR-channel-01, RR-channel-13, RR-inspector-06 | Once unchanged states send nothing, the viewer gives the wrong advice more often |
| Wire contract | RR-channel-08, RR-inspector-06, the removal event of RR-x-01 | One version step, together with the viewer in `timewarp-dev-tools` |
| Constructor and base type rules | RR-generator-04, RR-generator-12, RR-generator-02 | All three stop at the first base type or interface. RR-plus-16 comes after |
| Persistence generator | RR-generator-08, RR-generator-03, RR-x-08 | Binding the attribute by symbol and moving it both change the extractor |
| Package content | RR-blazor-01, RR-blazor-14, RR-delivery-02, RR-delivery-09, then RR-delivery-11 | The file list in RR-delivery-11 should record the corrected packages |
| Samples | RR-consumers-02, RR-plus-01, RR-delivery-07, then RR-x-05 | The new check fails until the faults are fixed |
| Route stack | RR-plus-03, RR-plus-04, RR-plus-08 | RR-plus-17 removes the page notifier only after RR-plus-04 |

## Ranking

Every open finding appears once. Order inside a list is the rank.

### 1. Violations that happen today and lose data, stop an app, or ship the wrong thing

| Rank | Finding | In short |
|------|---------|----------|
| 1 | RR-plus-01 | An app that uses Plus without persistence does not start in Development |
| 2 | RR-x-04 | Stored data that cannot be read is overwritten |
| 3 | RR-delivery-01 | An end-to-end run can record a pass for another worktree's build |
| 4 | RR-core-01 | Reset does not cancel running actions |
| 5 | RR-x-02 | A failed save or render check undoes a finished action |
| 6 | RR-x-01 | Removed states come back |
| 7 | RR-generator-01 | Generated methods lose the `?` on parameters |
| 8 | RR-consumers-01 | All five tutorials fail when followed |
| 9 | RR-consumers-02 | Sample 00 server does not respond outside Development |
| 10 | RR-blazor-01 | Every consumer gets the package's `tsconfig.json` |
| 11 | RR-x-03 | Nothing announces a loaded state |
| 12 | RR-core-03 | States are never disposed |
| 13 | RR-channel-01 | Every action is reported as a change |
| 14 | RR-channel-04 | The manifest can be sent too early and lost |

### 2. Violations that happen today with a smaller effect

RR-plus-05, RR-plus-04, RR-plus-03, RR-delivery-02, RR-channel-05, RR-core-06, RR-blazor-04, RR-delivery-03, RR-plus-06, RR-blazor-10, RR-blazor-09, RR-core-07

### 3. Violations in the packaged viewer

Rank these only if RR-channel-10 is rejected: RR-channel-06, RR-inspector-01, RR-inspector-02, RR-inspector-03, RR-inspector-04, RR-inspector-06, RR-inspector-05

### 4. Constructed Violations

No org repository was found with the trigger. RR-x-06 is first because fixing RR-core-03 would make it happen after every reset.

RR-x-06, RR-generator-02, RR-blazor-02, RR-blazor-03, RR-core-05, RR-clone-01, RR-clone-02, RR-clone-03, RR-generator-04, RR-generator-03, RR-generator-05, RR-plus-13, RR-blazor-06, RR-blazor-07, RR-blazor-08, RR-channel-07, RR-channel-08, RR-channel-09, RR-clone-04,
RR-clone-05, RR-core-08, RR-plus-08, RR-plus-09, RR-plus-10, RR-plus-11, RR-plus-12, RR-inspector-07

### 5. Opportunities

| Kind | Findings, in rank order |
|------|-------------------------|
| Remove a cause or a large amount of code | RR-channel-10, RR-core-09, RR-clone-06, RR-blazor-11, RR-x-07, RR-x-05, RR-plus-16, RR-generator-08, RR-generator-06, RR-x-08 |
| Close a hole in a check | RR-delivery-05, RR-delivery-07, RR-delivery-11, RR-delivery-08, RR-generator-07, RR-generator-12, RR-delivery-06, RR-consumers-04, RR-clone-09, RR-core-12 |
| Keep data private, or show a failure | RR-blazor-12, RR-channel-12, RR-delivery-09, RR-channel-14 |
| Give a fact one owner | RR-generator-11, RR-clone-07, RR-channel-11, RR-inspector-08 |
| Avoid repeated work | RR-delivery-04, RR-inspector-09, RR-channel-13, RR-blazor-15, RR-delivery-10, RR-delivery-12 |
| Delete unused code | RR-plus-17, RR-blazor-13, RR-core-11, RR-delivery-13, RR-core-10, RR-plus-15, RR-consumers-05, RR-channel-15, RR-inspector-10, RR-generator-10, RR-clone-08, RR-blazor-14 |
| Correct text | RR-consumers-06, RR-generator-09, RR-generator-13, RR-plus-18, RR-channel-16, RR-inspector-11 |

RR-clone-06 has the best evidence of cost in an app that runs today: `timewarp-dev-tools` copies its whole repository map on every keystroke in the filter box.

## Targeted check

One scratch program was run in `/tmp/rr186-synthesis-check`, outside the repository, to test the fix proposed for RR-channel-01. It uses small classes with the same `Guid` property and constructor shape as `State<T>` and `BlueState`, not the product's own types.

| Case | Result |
|------|--------|
| Today, state with a `(Guid guid, int count)` JSON constructor | The stored `Guid` is restored |
| Today, state with a parameterless constructor | The stored `Guid` is ignored |
| `[JsonIgnore]` on `Guid`, load an old entry | The count loads, and the `Guid` is empty |
| A modifier that skips `Guid` in one copy of the options | Two instances with equal data give equal JSON, and type information is cached |

The folder was left in place, because a hook refused the command that would have deleted it.

## For the challenge

- Every finding so far was raised by one model, `claude-opus-5-6`: nine boundary sessions and this one. A challenger on another model gives full independence.
- This session raised RR-x-01 to RR-x-08 and wrote the corrections above, so it cannot challenge those.
- Most useful to test, because they were read and not run: RR-x-01 (persistence case), RR-x-06, RR-core-01, RR-delivery-01, and the claim that the hand-written load in `timewarp-architecture` is not needed.
- Coverage is unchanged. `documentation/topics/`, `ai-context.md`, the end-to-end assertions and the small tool folders are still unread (`coverage.md`), so no statement here covers them. This session read one end-to-end file, the persistence page test.

Status: complete
