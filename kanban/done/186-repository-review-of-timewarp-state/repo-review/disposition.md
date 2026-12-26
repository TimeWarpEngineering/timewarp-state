# Disposition

- Author: claude-opus-5-6 / ff623833-dbe4-4a33-88e4-3a51c92d8e81. `opus / ff623833` in the By column is this session.
- Independence: this session raised and challenged none of these findings. It is the same model as the one that raised them. The challengers were other models: grok-4.7 in round 1 and gpt-6.3-astra in round 2.
- Input: the host's Verified receipts in `state.md`, both challenge rounds, `synthesis.md` and `findings.md`. No build, test suite or audit was run. One scratch compile was run (see Fact settled here).

## Result

| Verdict | Count |
|---------|-------|
| Accept | 67 |
| Revise | 45 |
| Reject | 0 |
| Escalate | 0 |
| Total | 112 |

- All 112 open findings have a receipt. Verification gaps: none. Not double-checked: 0. Correction not confirmed: 0.
- The 9 merged findings get no verdict of their own. The finding they were merged into carries it (last table).
- For 43 of the 45 revised findings, the second challenger corrected the first correction again. The review allows two rounds, so nobody checked that last wording. The two exceptions are RR-plus-03 and RR-channel-06, where round 2 upheld the correction.
- Coverage is partial (`coverage.md`). `documentation/topics/`, `ai-context.md`, the end-to-end assertions and the small tool folders were not read.

After the corrections there are 32 Violations that happen today, 22 constructed Violations, 53 Opportunities and 5 constructed Opportunities. Constructed means that no org repository was found with the trigger. A constructed finding is worth fixing when another task already changes that code, and rarely on its own.

## What changed against the synthesis

| Finding | Change |
|---------|--------|
| RR-plus-08 | Now happens in ordinary use: `timewarp-dev-tools-app` runs this path. It moves from list 4 to list 2 of the ranking |
| RR-consumers-01 | Now an Opportunity: the samples are right and the text is wrong. It keeps its place in the order, because new users follow these steps |
| RR-plus-06 | Now an Opportunity: the suffix is intended and tested |
| RR-core-08, RR-channel-09, RR-plus-09, RR-plus-13 | Now constructed Opportunities. For the first three the code does what its Design region says. For RR-plus-13 nothing makes a state clear its cache key |
| RR-generator-06 | Now constructed, with a smaller effect |
| RR-x-03 | The telemetry part holds only for an explicit reload |
| RR-x-06 | Does not happen after every reset. It is still a small fix to make before RR-core-03 |
| RR-x-07 | The missing tests are real, but they do not share one cause |
| RR-plus-16, RR-plus-11 | Copic uses the Policies package. Deleting it needs a migration there |

## Fact settled here

The two challengers disagreed about RR-delivery-09. Round 1 said: "Roslyn does not apply `PathMap` to the PDB path stored in the PE". Round 2 said that it does.

A scratch library was compiled twice with SDK 11.0.101 in `/tmp/rr186-disp/pm`, outside the repository:

| Build | PDB path in the DLL |
|-------|---------------------|
| Plain | `/tmp/rr186-disp/pm/obj/Release/net11.0/pm.pdb` |
| With `PathMap` set | `/_/obj/Release/net11.0/pm.pdb` |

Round 2 is right, so the original fix stands. The check set `PathMap` directly. That a CI build sets it comes from the challengers' reading of the SDK files.

## Challengers overruled

Where the rounds differ on a fix, round 2 is used. These round 1 statements are not followed:

| Finding | Round 1 | Why not |
|---------|---------|---------|
| RR-delivery-09 | "`ContinuousIntegrationBuild=true` does not remove that path" | The compile above |
| RR-plus-05 | "if the list is empty, log and return" | It would also hide a real mismatch, and a new action can refill the list after the reset |
| RR-blazor-04 | "Delete the three members" | One of them can still be reported in rare cases, so each needs a decision |
| RR-inspector-07 | "Map the batch before storing any span" | Not needed: the endpoint already skips a span that is rejected |
| RR-plus-17 | An existing test "covers the oversize `GoBack`" | It does not cover the exact-depth and single-entry cases |
| RR-consumers-05 | Lists the Bootstrap copies and the Redux images as unused | The pages reference the stylesheets, and the documentation build publishes the images |

## Questions for the owner

None of these blocks the recommendations. Each has a proposed answer, and the tasks that depend on it will say so.

| Question | Findings that depend on it | Proposed answer |
|----------|----------------------------|-----------------|
| Q1. Should the timers feature be deleted from Plus? It is documented, but no org app uses it | RR-plus-17 (timers part), RR-plus-09, RR-plus-10 | Yes. The other two then need no fix |
| Q2. Should the Policies package be retired after its useful rules move into analyzers and Copic is migrated? | RR-plus-16, RR-plus-11, RR-plus-12, RR-x-08 | Yes. RR-plus-11 then needs no fix, and RR-plus-12 becomes part of RR-generator-04 |
| Q3. Should CI collect code coverage from the unit suites, or should coverage collection be deleted? | RR-delivery-06 | Collect it, after RR-delivery-05. The repo audit asks for a collector, so deleting it needs a recorded exception |
| Q4. Is a documentation site build with `docfx` coming back? | RR-delivery-10 (`docfx` part) | If not, delete the tool. The other five go either way |

## Notes for the recommendations

- RR-channel-10 comes first in its area. Once it is done, RR-channel-06, RR-inspector-01 to RR-inspector-11, and the Hosting and App parts of RR-channel-11, RR-channel-15 and RR-channel-16 need no fix in this repository.
- The viewer in `timewarp-dev-tools` has the faults of RR-inspector-01 to RR-inspector-05 too (`synthesis.md`). Deleting the copy here does not fix them there.
- Until RR-channel-10 is done, the viewer in sample 04 can be reached from other machines (RR-channel-06). If the deletion will wait, make that small fix first.
- RR-blazor-11 is the one fix for RR-blazor-02, RR-blazor-04 and the first part of RR-blazor-03.
- The groups under Fix together in `synthesis.md` still hold, with the corrections here.


## Core

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-core-01 | Accept | Violation | The dispatched token belongs to the instance from before the clone, and `store.cs:203-206` cancels only the live clone. Fix: the store entry owns the token source (with RR-core-09). | [1](challenge/round-1/rr-core-01.md) Uphold | opus / ff623833 |
| RR-core-03 | Accept | Violation | `Store` is not disposable, and `RemoveStateByName` cancels but does not dispose (`store.cs:191-208`). Use the fix from synthesis Corrections: keep the container, dispose the live state on removal and at the end of the scope, and keep `IsDisposed` out of the clone. | [1](challenge/round-1/rr-core-03.md) Uphold | opus / ff623833 |
| RR-core-05 | Accept | Violation, constructed | Order 200 runs before the state exists, so there is no task to wait for (`state-initialization-pre-processor.cs:42-43,70`). Fix: look for the task again after creation, or call `GetState` and then wait. | [1](challenge/round-1/rr-core-05.md) Uphold | opus / ff623833 |
| RR-core-06 | Accept | Violation | `nameof` on the behavior gives `StateTransactionBehavior`, never the request (`state-transaction-behavior.cs:153-159`). Fix: pass `typeof(TRequest)`. | [1](challenge/round-1/rr-core-06.md) Uphold | opus / ff623833 |
| RR-core-07 | Accept | Violation | Events 202 and 705 carry the names of 201 and 707 (`event-ids.cs:37-38,67-69`). The numeric ids are right, so only filters by name are affected. | [1](challenge/round-1/rr-core-07.md) Uphold | opus / ff623833 |
| RR-core-08 | Revise | Opportunity, constructed | The converter follows its own Design region but is wider than the generated schema: it rounds fractions, accepts undefined enum numbers and turns UTC dates into local time. No org caller sends these. Fix: Table-driven tests that record the cases. Stricter rules only if a conversion contract asks for them. | [1](challenge/round-1/rr-core-08.md) Revise; [2](challenge/round-2/rr-core-08.md) Revise | opus / ff623833 |
| RR-core-09 | Accept | Opportunity | Four dictionaries share one key and are updated by hand in every store operation (`store.cs:30-37`). One private entry per state is the base for the other store fixes. | [1](challenge/round-1/rr-core-09.md) Uphold | opus / ff623833 |
| RR-core-10 | Accept | Opportunity | The method ignores the collection it is given and reads a process-wide snapshot. Its only caller is a test. The two test app hosts take the new logger shape. | [1](challenge/round-1/rr-core-10.md) Uphold | opus / ff623833 |
| RR-core-11 | Accept | Opportunity | The challenger traced each item and found no reader or caller. The one reachable check (a null service collection) can go with the rest. | [1](challenge/round-1/rr-core-11.md) Uphold | opus / ff623833 |
| RR-core-12 | Accept | Opportunity | An unused reference is not written to the assembly manifest, so the test cannot see it. The nuspec allow-list test does. Fix: correct the Design region and name that test. | [1](challenge/round-1/rr-core-12.md) Uphold | opus / ff623833 |

## Clone

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-clone-01 | Revise | Violation, constructed | A member type without a parameterless constructor can have its copy constructor called with null. It throws only when that constructor reads its argument. Fix: Leave same-type single-parameter constructors out of the candidates. Test an accessible and an inaccessible one. | [1](challenge/round-1/rr-clone-01.md) Revise; [2](challenge/round-2/rr-clone-01.md) Revise | opus / ff623833 |
| RR-clone-02 | Accept | Violation, constructed | Immutable and frozen branches add to the map after copying elements, so a cycle inserts twice and `Dictionary.Add` throws. Fix: look in the map again just before the add. | [1](challenge/round-1/rr-clone-02.md) Uphold | opus / ff623833 |
| RR-clone-03 | Accept | Violation, constructed | `ReferenceAssemblyProblem` never sees non-public members, so they are lost silently. Choice made here: read the implementation assembly. Reporting TWSG002 instead would reject plain DTO classes that work today. | [1](challenge/round-1/rr-clone-03.md) Uphold | opus / ff623833 |
| RR-clone-04 | Accept | Violation, constructed | The inner dictionary is built without a comparer (`collections.cs:145-148`), and `cloning.md` says comparers are shared. Fix: clone the wrapped dictionary and wrap the clone. | [1](challenge/round-1/rr-clone-04.md) Uphold | opus / ff623833 |
| RR-clone-05 | Accept | Violation, constructed | Roslyn does not return the backing field of a field-like event, so nothing copies it. Choice made here: keep the behavior and correct the Design region, because the metadata path already drops subscribers on purpose. | [1](challenge/round-1/rr-clone-05.md) Uphold | opus / ff623833 |
| RR-clone-06 | Revise | Opportunity | Immutable sealed types are copied on every action. The filter box in `timewarp-dev-tools` copies its repository map. The time was not measured. Fix: Share a sealed type only when every instance field in its hierarchy is proven visible, read-only and shareable. A clean metadata check is not proof. Keep recursive types cloned. | [1](challenge/round-1/rr-clone-06.md) Revise; [2](challenge/round-2/rr-clone-06.md) Revise | opus / ff623833 |
| RR-clone-07 | Accept | Opportunity | A collection kind is named in seven or more places and nothing ties them together. RR-clone-04 is one result. Fix: one row per kind, with required members. | [1](challenge/round-1/rr-clone-07.md) Uphold | opus / ff623833 |
| RR-clone-08 | Revise | Opportunity | The construction text is emitted in two places, and a dispatch depth and two name checks are redundant. Fix: Merge them, but keep the fallback to the constructor accessor. Keep the Design sentences on output equality and history. The golden file is the check. | [1](challenge/round-1/rr-clone-08.md) Revise; [2](challenge/round-2/rr-clone-08.md) Revise | opus / ff623833 |
| RR-clone-09 | Accept | Opportunity | `TimeWarp.State.Plus` matches no assembly, and no test mentions the list. Keep `TimeWarp.State` and `timewarp-state-plus`, and test the fields of both bases. | [1](challenge/round-1/rr-clone-09.md) Uphold | opus / ff623833 |

## Generator and analyzers

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-generator-01 | Accept | Violation | The signature text omits the nullable annotation (`action-set-constructor-parser.cs:142,190`), and warnings are errors in org repos. Fix: add the annotation to the signature type only, not to the `typeof` text. | [1](challenge/round-1/rr-generator-01.md) Uphold | opus / ff623833 |
| RR-generator-02 | Accept | Violation, constructed | The rule reads only directly named interfaces, so `IAction` through `IBaseAction` is missed. No misplaced action was found. Fix: a symbol action that uses `AllInterfaces`. | [1](challenge/round-1/rr-generator-02.md) Uphold | opus / ff623833 |
| RR-generator-03 | Accept | Violation, constructed | Both shapes emit code that does not compile, and no TWSG diagnostic says why. Fix: check for the member and for the request type, and report TWSG003. | [1](challenge/round-1/rr-generator-03.md) Uphold | opus / ff623833 |
| RR-generator-04 | Accept | Violation, constructed | The container needs a public constructor, and TWS0009 accepts an internal one or `ICloneable`. Fix: require a public constructor on every concrete state, at any depth. | [1](challenge/round-1/rr-generator-04.md) Uphold | opus / ff623833 |
| RR-generator-05 | Accept | Violation, constructed | TWS0002 looks only inside handler types, and a `[Reducer]` method is outside one. The org reducers found only assign fields. | [1](challenge/round-1/rr-generator-05.md) Uphold | opus / ff623833 |
| RR-generator-06 | Revise | Opportunity, constructed | State's copy of Mediator's reader lacks the fallback for a name that an inaccessible type duplicates. The response can be missing from the manifest. Handler names are not affected. Fix: Port the accessible-candidate lookup, or use Mediator's reader and delete the copy. | [1](challenge/round-1/rr-generator-06.md) Revise; [2](challenge/round-2/rr-generator-06.md) Revise | opus / ff623833 |
| RR-generator-07 | Accept | Opportunity | A correctly placed attribute is dropped, and an existing test asserts the silence. Fix: report the reason on the attribute, as TWS0014 does. | [1](challenge/round-1/rr-generator-07.md) Uphold | opus / ff623833 |
| RR-generator-08 | Revise | Opportunity | A generation failure is reported or silent depending on `ServedBefore`. Persistence discovery matches a short attribute name. Fix: Report TWSG003 for every recognized action set, and bind the attribute by its full name. Keep generating class overloads with a different signature. | [1](challenge/round-1/rr-generator-08.md) Revise; [2](challenge/round-2/rr-generator-08.md) Revise | opus / ff623833 |
| RR-generator-09 | Accept | Opportunity | Roslyn 5.12.0 reruns the transform for unchanged trees, so four Design regions are wrong. The fix also stores plain diagnostic data in the graph instead of `Diagnostic`. | [1](challenge/round-1/rr-generator-09.md) Uphold | opus / ff623833 |
| RR-generator-10 | Accept | Opportunity | The three type names exist in neither State nor Mediator beta.13, and `GetParameters` has no caller. | [1](challenge/round-1/rr-generator-10.md) Uphold | opus / ff623833 |
| RR-generator-11 | Revise | Opportunity | The three placement checks accept different shapes on purpose, so one shared rule would be wrong. Only helpers are duplicated, and one removes every `ActionSet` in a name instead of the suffix. Fix: Share the suffix removal, `IsPartial`, the state interface name and the partial header. Leave each check's own limits. | [1](challenge/round-1/rr-generator-11.md) Revise; [2](challenge/round-2/rr-generator-11.md) Revise | opus / ff623833 |
| RR-generator-12 | Accept | Opportunity | The rule stops at the first base type, so `CacheableWeatherState` and `AuthorizationState` are not checked. Fix: walk the chain and take the type argument from `State<T>`. | [1](challenge/round-1/rr-generator-12.md) Uphold | opus / ff623833 |
| RR-generator-13 | Revise | Opportunity (documentation drift) | The TWS0001 page names a test file that does not exist. The TWS0009 topics mostly match today's rule. Fix: Correct or delete the TWS0001 page. Change the TWS0009 text together with RR-generator-04. | [1](challenge/round-1/rr-generator-13.md) Revise; [2](challenge/round-2/rr-generator-13.md) Revise | opus / ff623833 |

## Blazor

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-blazor-01 | Accept | Violation | The removal target hangs on a target name that TypeScript 7.0.1 no longer has. The published beta.26 package contains the file. Fix: `Pack="false"` on the content item. | [1](challenge/round-1/rr-blazor-01.md) Uphold | opus / ff623833 |
| RR-blazor-02 | Revise | Violation, constructed | A trigger check that returns false can suppress the next render when no other flag is set, including the render of the handler that caused it. Fix: Delete `ShouldReRenderWasCalled`. Test a rejected trigger followed by an ordinary event. | [1](challenge/round-1/rr-blazor-02.md) Revise; [2](challenge/round-2/rr-blazor-02.md) Revise | opus / ff623833 |
| RR-blazor-03 | Accept | Violation, constructed | The veto outlives the synchronous call, and reflection reads public properties only. RR-blazor-11 fixes the first part. The private cascading parameter needs its own change. | [1](challenge/round-1/rr-blazor-03.md) Uphold | opus / ff623833 |
| RR-blazor-04 | Revise | Violation | `UntrackedParameter` is never set, `RenderTrigger` is overwritten in normal use, and `StateHasChanged` is reported only in rare flag combinations. The Design region describes two others wrongly. Fix: Remove a value or give it a meaning a test can see, as part of RR-blazor-11. | [1](challenge/round-1/rr-blazor-04.md) Revise; [2](challenge/round-2/rr-blazor-04.md) Revise | opus / ff623833 |
| RR-blazor-06 | Accept | Violation, constructed | Re-listing `IDisposable` hides the disposal of `InputBase`. Fix: drop it from the base list and override `Dispose(bool)`. | [1](challenge/round-1/rr-blazor-06.md) Uphold | opus / ff623833 |
| RR-blazor-07 | Accept | Violation, constructed | Two closed forms of one generic input get the same `Id`. Fix: count by name, as `TimeWarpStateComponent` does. | [1](challenge/round-1/rr-blazor-07.md) Uphold | opus / ff623833 |
| RR-blazor-08 | Accept | Violation, constructed | Reading `Token` on a disposed source throws. Fix: store the token once. | [1](challenge/round-1/rr-blazor-08.md) Uphold | opus / ff623833 |
| RR-blazor-09 | Accept | Violation | The text ends after `Add` in both the source and the shipped script. Fix: name `<TimeWarpJavaScriptInterop />` and the first interactive render. | [1](challenge/round-1/rr-blazor-09.md) Uphold | opus / ff623833 |
| RR-blazor-10 | Accept | Violation | The line is written right after the send starts (`json-request-handler.cs:115-117`). Fix: await, then log. | [1](challenge/round-1/rr-blazor-10.md) Uphold | opus / ff623833 |
| RR-blazor-11 | Revise | Opportunity | Six flags are cleared in two unequal places. The missed private cascading parameter has another cause. Fix: One stored reason, and a parameter veto that ends when the synchronous call returns its task, also on an exception. A pending subscription reason must survive the `ReRender()` that follows it. | [1](challenge/round-1/rr-blazor-11.md) Revise; [2](challenge/round-2/rr-blazor-11.md) Revise | opus / ff623833 |
| RR-blazor-12 | Revise | Opportunity | Every JavaScript dispatch prints its payload to the browser console. The payloads found are counter amounts, not user data. Fix: Remove the dispatch log line and rebuild the script. Keep `logger.js`: both external hosts and the test app import it. | [1](challenge/round-1/rr-blazor-12.md) Revise; [2](challenge/round-2/rr-blazor-12.md) Revise | opus / ff623833 |
| RR-blazor-13 | Revise | Opportunity | Most of the list is unused, but Copic calls `RegisterRenderTriggerCondition` and `ShouldReRender<TState>`. Fix: Delete the obsolete render-subscription types, the JSON request templates, the empty constructor and the branch that cannot run. Keep those two methods. Check a publish before removing the warning lists. | [1](challenge/round-1/rr-blazor-13.md) Revise; [2](challenge/round-2/rr-blazor-13.md) Revise | opus / ff623833 |
| RR-blazor-14 | Accept | Opportunity | Nothing imports the two folders, and one declaration file imports a path that does not exist. Fix: move the sources out of `wwwroot` and stop emitting declarations. | [1](challenge/round-1/rr-blazor-14.md) Uphold | opus / ff623833 |
| RR-blazor-15 | Accept | Opportunity | Each read allocates and looks up again before it finds the existing entry. The cost is not measured. Fix: check first inside the existing lock, delete the sidecar page, and correct the Design example. | [1](challenge/round-1/rr-blazor-15.md) Uphold | opus / ff623833 |

## Plus and Policies

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-plus-01 | Accept | Violation | The container validates every handler in Development, and `IPersistenceService` is not registered. Samples 02 and 03 have this shape. Fix: make the dependency optional. | [1](challenge/round-1/rr-plus-01.md) Uphold | opus / ff623833 |
| RR-plus-03 | Revise | Violation | `timewarp-architecture` never calls `AddTimeWarpStateRouting()`, the container picks the constructor without the reconciler, and nothing reports it. The stale stack is not on screen there. Fix: Make the sender-only and the JSON constructor non-public, so the missing registration fails. | [1](challenge/round-1/rr-plus-03.md) Revise; [2](challenge/round-2/rr-plus-03.md) Uphold | opus / ff623833 |
| RR-plus-04 | Accept | Violation | The route is stored only on the first render, so a parameter change or a late title is missed, and `GoBack` counts from the wrong entry. Fix: record when the URL or title changes, and compare the top entry with the current address. | [1](challenge/round-1/rr-plus-04.md) Uphold | opus / ff623833 |
| RR-plus-05 | Revise | Violation | A reset during a tracked action makes its completion throw on an empty list, before the intended message is built. Fix: Tell a completion from before the reset apart from a real mismatch, keep the message for the second, and use `string.Join`. Test an empty and a refilled list. | [1](challenge/round-1/rr-plus-05.md) Revise; [2](challenge/round-2/rr-plus-05.md) Revise | opus / ff623833 |
| RR-plus-06 | Revise | Opportunity | `ShortHash` returns the last six characters on purpose: its Design comment and a test in `timewarp-architecture` say so. Git cannot look up a suffix. Fix: Return the first seven characters and change that test with it, or delete the property. | [1](challenge/round-1/rr-plus-06.md) Revise; [2](challenge/round-2/rr-plus-06.md) Revise | opus / ff623833 |
| RR-plus-08 | Revise | Violation, produced | A second navigation while the title is read can store one page's URL with another page's title, and can drop newer entries. `timewarp-dev-tools-app` runs this path. Fix: Read the address and the title in one script call, and discard a stale result before changing the stack. | [1](challenge/round-1/rr-plus-08.md) Revise; [2](challenge/round-2/rr-plus-08.md) Revise | opus / ff623833 |
| RR-plus-09 | Revise | Opportunity, constructed | Every request that is not internal counts as activity, by design. A warning handler that sends an action postpones the longer timer. No org host uses it. Fix: Delete timers (Q1), or add a way to opt out of counting as activity. | [1](challenge/round-1/rr-plus-09.md) Revise; [2](challenge/round-2/rr-plus-09.md) Revise | opus / ff623833 |
| RR-plus-10 | Accept | Violation, constructed | Each clone captures the context again. Fix: pass the existing one on. Not needed if timers are deleted (Q1). | [1](challenge/round-1/rr-plus-10.md) Uphold | opus / ff623833 |
| RR-plus-11 | Revise | Violation, constructed | The policy demands internal action sets without asking whether the assembly is an application or a library. Plus would fail it. Copic, an application, does call it. Fix: A library mode, like the one the handler policy has. Not needed if the package is retired (Q2). | [1](challenge/round-1/rr-plus-11.md) Revise; [2](challenge/round-2/rr-plus-11.md) Revise | opus / ff623833 |
| RR-plus-12 | Accept | Violation, constructed | `Guid`, `DateTime` and enums pass the policy although the container cannot supply them. The rule should move into TWS0009 with RR-generator-04 (Q2). | [1](challenge/round-1/rr-plus-12.md) Uphold | opus / ff623833 |
| RR-plus-13 | Revise | Opportunity, constructed | Clearing a cacheable state's data without its cache key can skip the next fetch until the cache expires. No org app does both on one instance in time. Fix: The base class invalidates the cache and then asks the derived state to clear its data. | [1](challenge/round-1/rr-plus-13.md) Revise; [2](challenge/round-2/rr-plus-13.md) Revise | opus / ff623833 |
| RR-plus-15 | Accept | Opportunity | The fallback reads entries under the old short name. That name is shared by every type that has it, so a state can load another state's data. Breaking old browser entries is allowed. | [1](challenge/round-1/rr-plus-15.md) Uphold | opus / ff623833 |
| RR-plus-16 | Revise | Opportunity | The policies overlap the analyzers in part. Copic uses four of them, so the synthesis statement that only two test projects here use the package is wrong. Fix: Move the rules worth keeping into analyzers with failing examples, migrate Copic, then retire the package (Q2). | [1](challenge/round-1/rr-plus-16.md) Revise; [2](challenge/round-2/rr-plus-16.md) Revise | opus / ff623833 |
| RR-plus-17 | Revise | Opportunity | Part of the list is in use: two hosts import `download-file.js`, the test app uses the theme, and the absence test guards a removal. Fix: Delete the unused interface, the unread attribute, the template tests and the duplicate setting. Move the notifier with RR-plus-04. Keep the boundary cases of the go-back tests. Timers are Q1. | [1](challenge/round-1/rr-plus-17.md) Revise; [2](challenge/round-2/rr-plus-17.md) Revise | opus / ff623833 |
| RR-plus-18 | Accept | Opportunity | Every listed text disagrees with the code. The `TwPageTitle` comment belongs to RR-plus-04. | [1](challenge/round-1/rr-plus-18.md) Uphold | opus / ff623833 |

## Telemetry and export

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-channel-01 | Revise | Violation | With snapshots and the default transaction on, a later action on a captured `State<T>` is sent as a change only because the clone has a new `Guid`. Fix: Leave the `Guid` out of the telemetry JSON only. Test an action that changes nothing through the real pipeline. | [1](challenge/round-1/rr-channel-01.md) Revise; [2](challenge/round-2/rr-channel-01.md) Revise | opus / ff623833 |
| RR-channel-04 | Revise | Violation | The manifest is posted once, and is lost if the viewer is running but not yet listening. The race was not observed. The host that does this is `timewarp-architecture`. Fix: An HTTP health check on the viewer resource that host uses, and a short background retry. The two-second limit is intended. | [1](challenge/round-1/rr-channel-04.md) Revise; [2](challenge/round-2/rr-channel-04.md) Revise | opus / ff623833 |
| RR-channel-05 | Accept | Violation | The exporter sends without `SuppressInstrumentationScope`, and `timewarp-architecture` traces outgoing HTTP. Fix: open that scope around the send. | [1](challenge/round-1/rr-channel-05.md) Uphold | opus / ff623833 |
| RR-channel-06 | Revise | Violation | The packaged viewer gets only a port, so it binds every interface with no sign-in. Sample 04 starts it this way. Fix: Set the full loopback URL from a callback and test the binding. Not needed after RR-channel-10. | [1](challenge/round-1/rr-channel-06.md) Revise; [2](challenge/round-2/rr-channel-06.md) Uphold | opus / ff623833 |
| RR-channel-07 | Accept | Violation, constructed | A body over 1 MiB gets a 413 and every span in it is lost. Fix: split the batch by size before the post. | [1](challenge/round-1/rr-channel-07.md) Uphold | opus / ff623833 |
| RR-channel-08 | Accept | Violation, constructed | The wire tag is the short name and the cache uses the full name. Fix: send the full name in its own tag, in one contract step with the viewer in `timewarp-dev-tools`. | [1](challenge/round-1/rr-channel-08.md) Uphold | opus / ff623833 |
| RR-channel-09 | Revise | Opportunity, constructed | `localhost:5288` parses as an absolute address with the scheme `localhost`. The server accepts it and then fails silently, and the browser rejects it. Fix: One http(s) check shared by all readers. Each keeps its own way to fail. | [1](challenge/round-1/rr-channel-09.md) Revise; [2](challenge/round-2/rr-channel-09.md) Revise | opus / ff623833 |
| RR-channel-10 | Accept | Opportunity | The condition task 176 set for removal is met: `timewarp-architecture` pins `TimeWarp.DevTools.State` and uses neither old package. First give sample 04 and the wasm exporter test a replacement. | [1](challenge/round-1/rr-channel-10.md) Uphold | opus / ff623833 |
| RR-channel-11 | Accept | Opportunity | The variable is declared three times, the discovery path twice, and the URL join three times. Tests exist only to keep them equal. Fix: one linked file. The Hosting copies go with RR-channel-10. | [1](challenge/round-1/rr-channel-11.md) Uphold | opus / ff623833 |
| RR-channel-12 | Revise | Opportunity | The three HTTP senders hide a failed or refused post. The other catches listed cover mapping, shutdown or skipped snapshots. Fix: Log the first failure with its status or exception, stay quiet on shutdown and repeats, and log the recovery. | [1](challenge/round-1/rr-channel-12.md) Revise; [2](challenge/round-2/rr-channel-12.md) Revise | opus / ff623833 |
| RR-channel-13 | Accept | Opportunity | The recorder asks the resolver, which builds new type information each time. `TryGetTypeInfo` on the options returns the cached one. The cost is not measured. Do it with RR-channel-01. | [1](challenge/round-1/rr-channel-13.md) Uphold | opus / ff623833 |
| RR-channel-14 | Revise | Opportunity (evidence gap) | A cancelled request is stored as a failed span with its exception. No source says what telemetry should do. Fix: Write the rule in the telemetry Design region: request cancellation gets a tag and no error, and an unrelated timeout stays an error. The token flag alone cannot tell them apart. | [1](challenge/round-1/rr-channel-14.md) Revise; [2](challenge/round-2/rr-channel-14.md) Revise | opus / ff623833 |
| RR-channel-15 | Revise | Opportunity | The wasm convenience registration and the assembly marker are unused, and two checks run twice. The environment fallback and the project registration are in use on purpose. Fix: Delete the first two. Keep the filter in the span mapping and drop the one in the server exporter. Resolve type information once. | [1](challenge/round-1/rr-channel-15.md) Revise; [2](challenge/round-2/rr-channel-15.md) Revise | opus / ff623833 |
| RR-channel-16 | Revise | Opportunity (documentation drift) | The Design region and readme leave out the recorded exception, the Debug level of skipped snapshots, the second ingest route and the browser exporter. Fix: Correct those texts. The Hosting and App readme sections go with RR-channel-10. | [1](challenge/round-1/rr-channel-16.md) Revise; [2](challenge/round-2/rr-channel-16.md) Revise | opus / ff623833 |

## Packaged viewer

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-inspector-01 | Accept | Violation | The previous value is searched for in the trimmed rows. Fix: keep it on the row. | [1](challenge/round-1/rr-inspector-01.md) Uphold | opus / ff623833 |
| RR-inspector-02 | Accept | Violation | Rows trimmed while paused are never noted. Fix: a second map, merged on resume. | [1](challenge/round-1/rr-inspector-02.md) Uphold | opus / ff623833 |
| RR-inspector-03 | Accept | Violation | The first sequence is recomputed from the rows that remain. Fix: record it once per store. | [1](challenge/round-1/rr-inspector-03.md) Uphold | opus / ff623833 |
| RR-inspector-04 | Accept | Violation | An empty collection has no children and no text. Fix: show `[]` or `{}`. | [1](challenge/round-1/rr-inspector-04.md) Uphold | opus / ff623833 |
| RR-inspector-05 | Accept | Violation | A bool renders as an empty value, and the attribute needs `true` or `false`. Fix: write the strings, as the tree view does. | [1](challenge/round-1/rr-inspector-05.md) Uphold | opus / ff623833 |
| RR-inspector-06 | Accept | Violation | A reset in `timewarp-architecture` sends no snapshot although the option is on. Fix: send the reason with the span. It becomes more common after RR-channel-01. | [1](challenge/round-1/rr-inspector-06.md) Uphold | opus / ff623833 |
| RR-inspector-07 | Revise | Violation, constructed | A start time above the maximum fails the request after earlier spans are stored. A snapshot with a repeated key ends the page's circuit. Fix: Reject the time in `TryMap`, and refuse repeated keys at the three parse sites. | [1](challenge/round-1/rr-inspector-07.md) Revise; [2](challenge/round-2/rr-inspector-07.md) Revise | opus / ff623833 |
| RR-inspector-08 | Accept | Opportunity | Store facts are spread over the rows and a dictionary with a joined text key. One record per store also fixes RR-inspector-03. | [1](challenge/round-1/rr-inspector-08.md) Uphold | opus / ff623833 |
| RR-inspector-09 | Accept | Opportunity | Each span raises its own event, up to 512 per request. The page cost is not measured. Fix: one `AddRange` that raises one event. | [1](challenge/round-1/rr-inspector-09.md) Uphold | opus / ff623833 |
| RR-inspector-10 | Accept | Opportunity | The listed actions and fields have no reader in the page. Three setters check text that an enum would make impossible. | [1](challenge/round-1/rr-inspector-10.md) Uphold | opus / ff623833 |
| RR-inspector-11 | Revise | Opportunity (documentation drift) | Five statements are wrong: the default theme, the "only this route" CORS text in the readme and both endpoints, what a reconnect restores, and the pause flag. The rest of the listed text is accurate. Fix: Edit those statements only. | [1](challenge/round-1/rr-inspector-11.md) Revise; [2](challenge/round-2/rr-inspector-11.md) Revise | opus / ff623833 |

## Build and release

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-delivery-01 | Accept | Violation | The port is fixed, and any answer on it counts as ready. Two walks at once can test one build and record a pass for the other. Fix: a free port, and ready only from this run's own server. | [1](challenge/round-1/rr-delivery-01.md) Uphold | opus / ff623833 |
| RR-delivery-02 | Revise | Violation | The eight library packages produce symbol packages that the release never publishes. DevTools.App produces none. Fix: Embed the symbols and delete the separate symbol settings. The package test requires embedded symbols. | [1](challenge/round-1/rr-delivery-02.md) Revise; [2](challenge/round-2/rr-delivery-02.md) Revise | opus / ff623833 |
| RR-delivery-03 | Accept | Violation | The four scripts build and pack 4 projects of 13, and one runs `pkill -f dotnet`. Delete them with `ReadPackageId` and the two lines in `claude.md`. | [1](challenge/round-1/rr-delivery-03.md) Uphold | opus / ff623833 |
| RR-delivery-04 | Revise | Opportunity | `dev build` creates eight packages that the later pack step deletes. They are not the ones that miss web assets, and the time was not measured. Fix: Delete the automatic packing and the `=false` overrides. | [1](challenge/round-1/rr-delivery-04.md) Revise; [2](challenge/round-2/rr-delivery-04.md) Revise | opus / ff623833 |
| RR-delivery-05 | Revise | Opportunity | The nine unit suites and the packaging tests are built again and run in Debug after a Release build. The end-to-end app is already Release. Fix: Find the suites by their Fixie reference and run them in Release without building. `dev test` alone must still build. Leave the end-to-end clean. | [1](challenge/round-1/rr-delivery-05.md) Revise; [2](challenge/round-2/rr-delivery-05.md) Revise | opus / ff623833 |
| RR-delivery-06 | Accept | Opportunity | The collector sees only the test assembly, and nothing reads the result. Collect from the unit suites or delete it (Q3). | [1](challenge/round-1/rr-delivery-06.md) Uphold | opus / ff623833 |
| RR-delivery-07 | Revise | Opportunity | The command succeeds when the samples folder, the packaged consumer or the trimmed-publish sample is missing. Renaming an ordinary sample is still found. Fix: Return a failure for each missing input, with a test for each. | [1](challenge/round-1/rr-delivery-07.md) Revise; [2](challenge/round-2/rr-delivery-07.md) Revise | opus / ff623833 |
| RR-delivery-08 | Revise | Opportunity | The push filter leaves out files that the release guard counts as shipping. Merge `6ec25a6e` got no run for that reason. Fix: Add `.editorconfig`, `BannedSymbols.txt`, `.config/**` and `.tools/**` to the filter and test it. Do not switch to `paths-ignore`. Name the manual run in the release message. | [1](challenge/round-1/rr-delivery-08.md) Revise; [2](challenge/round-2/rr-delivery-08.md) Revise | opus / ff623833 |
| RR-delivery-09 | Accept | Opportunity | Both rounds confirm the local path in the published DLL. Round 2 upholds the original fix, a CI build property on `dev pack`, and the check below agrees. All four packed DLLs in `TimeWarp.State` need it, the analyzers included. | [1](challenge/round-1/rr-delivery-09.md) Revise; [2](challenge/round-2/rr-delivery-09.md) Uphold | opus / ff623833 |
| RR-delivery-10 | Accept | Opportunity | Only `fixie` is run. Delete the five unused tools. `docfx` depends on the docs job (Q4). | [1](challenge/round-1/rr-delivery-10.md) Uphold | opus / ff623833 |
| RR-delivery-11 | Revise | Opportunity | The package test checks that required files exist and ignores extra ones. That is how Blazor's `tsconfig.json` shipped. Fix: Check entries against an allowed list with patterns for changing names. Keep the parser fixtures. | [1](challenge/round-1/rr-delivery-11.md) Revise; [2](challenge/round-2/rr-delivery-11.md) Revise | opus / ff623833 |
| RR-delivery-12 | Revise | Opportunity | Each new tree adds a package ref that nothing deletes. Round 1 counted 27. The size is an estimate. Fix: Delete refs by age across the whole namespace. The server may free the space later. | [1](challenge/round-1/rr-delivery-12.md) Revise; [2](challenge/round-2/rr-delivery-12.md) Revise | opus / ff623833 |
| RR-delivery-13 | Revise | Opportunity | Much of the list has no effect, but `Directory.Build.targets` sets the file version and the end-to-end Chromium reader is in use. Fix: Delete the proven items and the duplicate version reader. Remove the file version override and the `CS7035` entry together. Leave the optional tool files unless someone shows they are unused. | [1](challenge/round-1/rr-delivery-13.md) Revise; [2](challenge/round-2/rr-delivery-13.md) Revise | opus / ff623833 |

## Samples, test app and documentation

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-consumers-01 | Revise | Opportunity (documentation drift) | None of the five tutorials gives a working app when followed. The samples beside them are right. Fix: Take the code from the compiled samples, and correct the install steps, versions and links. | [1](challenge/round-1/rr-consumers-01.md) Revise; [2](challenge/round-2/rr-consumers-01.md) Revise | opus / ff623833 |
| RR-consumers-02 | Accept | Violation | Both hosts call only `UseStaticFiles()`, so the Blazor script is a 404 outside Development. Fix: copy the asset setup of sample 04 into both hosts and both tutorials. | [1](challenge/round-1/rr-consumers-02.md) Uphold | opus / ff623833 |
| RR-consumers-04 | Accept | Opportunity | No test opens the eight pages. `ServerSidePersistenceTestPage` gets a test first, because RR-x-04 needs one. The other pages are decided one by one in that task. | [1](challenge/round-1/rr-consumers-04.md) Uphold | opus / ff623833 |
| RR-consumers-05 | Revise | Opportunity | Part of the list is in use or published: the JavaScript bridge in sample 03, the Bootstrap files and the documentation images. Fix: Delete the four analyzer fixtures, the three unused types with their import, the unread `UseHttp` property and the old reports. | [1](challenge/round-1/rr-consumers-05.md) Revise; [2](challenge/round-2/rr-consumers-05.md) Revise | opus / ff623833 |
| RR-consumers-06 | Accept | Opportunity | Every cited line was checked and is wrong as described. Fix the text, and keep version numbers only in the pin. | [1](challenge/round-1/rr-consumers-06.md) Uphold | opus / ff623833 |

## Spanning boundaries

| ID | Verdict | Kind | Rationale, or corrected finding and fix | Challenge | By |
|----|---------|------|------------------------------------------|-----------|----|
| RR-x-01 | Accept | Violation | `GetState` always creates, and `IStore` has no read that does not. Both store operations in the fix match the code. The persistence case was read, not run. | [1](challenge/round-1/rr-x-01.md) Uphold | opus / ff623833 |
| RR-x-02 | Accept | Violation | Rendering and saving run inside the transaction, so their exceptions undo a finished action. The failed save is the case that happens. No render check that throws was found. | [1](challenge/round-1/rr-x-02.md) Uphold | opus / ff623833 |
| RR-x-03 | Revise | Violation | A load from storage does not re-render the components that already show the state. The automatic load does reach telemetry, by the accident of handler name order. Only an explicit reload leaves its copy stale. Fix: Publish one notification after a successful load, for both rendering and telemetry. Keep waits that make the first displayed value the loaded one. | [1](challenge/round-1/rr-x-03.md) Revise; [2](challenge/round-2/rr-x-03.md) Revise | opus / ff623833 |
| RR-x-04 | Accept | Violation | The continuation logs the fault and completes, so nothing downstream learns of it (`store.cs:164-178`). The enum of outcomes stands as written in synthesis. | [1](challenge/round-1/rr-x-04.md) Uphold | opus / ff623833 |
| RR-x-05 | Accept | Opportunity | The command builds and publishes but never starts a sample. Fix the two sample faults first, or the new check fails. | [1](challenge/round-1/rr-x-05.md) Uphold | opus / ff623833 |
| RR-x-06 | Revise | Violation, constructed | When only the scoped registration applies, removing a `RouteState` that no action has replaced returns the same object with a cancelled token. It does not happen after every reset. Fix: Register it as transient. Test with the generated `PushRouteInfo`, because `ChangeRoute` ignores the token. | [1](challenge/round-1/rr-x-06.md) Revise; [2](challenge/round-2/rr-x-06.md) Revise | opus / ff623833 |
| RR-x-07 | Revise | Opportunity | Some lifetime cases are not tested: removal during an action, a failed initialization, and a new clone with equal data. The fakes explain only part of it. Fix: Focused tests with the real store and an in-memory storage double. Do not add telemetry to `test-app-client`, because that changes the app the end-to-end tests run. | [1](challenge/round-1/rr-x-07.md) Revise; [2](challenge/round-2/rr-x-07.md) Revise | opus / ff623833 |
| RR-x-08 | Accept | Opportunity | No core pipeline code uses these types. The five `Subscriptions_*` event ids have to move with the class, which synthesis did not list. Decide Q2 first. | [1](challenge/round-1/rr-x-08.md) Uphold | opus / ff623833 |

## Merged findings

| ID | Verdict carried by |
|----|--------------------|
| RR-core-02 | RR-x-01 |
| RR-core-04 | RR-x-04 |
| RR-blazor-05 | RR-x-02 |
| RR-plus-02 | RR-x-04 |
| RR-plus-07 | RR-x-02 |
| RR-plus-14 | RR-x-03 |
| RR-channel-02 | RR-x-03 |
| RR-channel-03 | RR-x-01 |
| RR-consumers-03 | RR-x-05 |

Status: complete
