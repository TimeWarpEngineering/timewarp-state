# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7bc143f563a4e62c44129706a411a0478a59a90f..8c26e0b384036d61929b290b22a52f71c359eeff
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/topics/cloning.md:47

Opportunity (documentation drift). The 'What is copied' section still says 'Records are copied field by field, not with `with`', and its list of types copied by reference does not mention the new rule. Trigger (produced): any state holding a sealed source record with only init or get-only shareable members, such as the test's `Snapshot(string Name)`, now keeps the same instance, and so does an immutable collection of them. Impact: a reader cannot tell when identity is kept, why a type from a referenced assembly is still copied, or when [CloneShared] is still needed. Fix: edit the document only. State that a sealed class or record declared in the same compilation is shared when every instance field in its hierarchy is readonly and shareable. List what still clones: recursive types, types with instance events, types with ignored or [CloneShared] members, and types from other assemblies. Qualify the records sentence to match. Recurrence: none needed beyond the existing sharing test; this is prose.

### M2 — Severity: nit — Status: open

- Location: tests/timewarp-state-tests/cloning/generated-clone-shape-fixtures.cs:257

Opportunity. An existing test lost its meaning. `Share_Auto_Property_Marked_With_Field_Target_CloneShared` (generated-clone-constructors-tests.cs) asserts that `SharedClock` keeps its identity because of `[field: CloneShared]`. Its fixture `public sealed class Clock;` is an empty sealed source class, so the new CanShareSealedObject rule shares it without the attribute. Trigger (produced): the current fixture; the assertion would pass even if the attribute were ignored. Impact: the runtime check of `[field: CloneShared]` no longer tests it. The emitted-text test with the `Stopwatch` member still covers the attribute, so this is a nit. Fix: give `Clock` a mutable member, for example `public int Ticks { get; set; }`, so that it clones unless the attribute is honoured. `ClockState` ignores its clock field, so its test is unaffected. Recurrence: the repaired test itself. Found by reading the fixture against the rule; not run.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-source-generator/state-clone-planner.cs:73

Violation, constructed. A state whose type is on the always-shared list is now registered with a clone that returns the same instance. The new root loop turns every Share root into `return source;`. Before, only value types got that, and a reference-type Share root had no registration, so StateCloneRegistry.Clone threw. Trigger (constructed): a concrete State<T> that also implements IComparer, IEqualityComparer or IServiceProvider, which IsShared matches before any field check. A search of the org's master checkouts for such a single-line state declaration found none. Impact: the snapshot and the live state would be one object, so rollback would silently do nothing instead of failing loudly. Fix: in the loop, call Fail for a slot with RegisterState instead of giving it an identity method. Recurrence: a generator test with a state that implements IComparer. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the planner change in state-clone-planner.cs, state-clone-planner.objects.cs and state-clone-planner.roots.cs, the slot, collection, dispatch, emit, diagnostics and subtype code it reaches, both test changes, the cloning document, and the recorded Results.

Correctness: the sharing rule matches the card. Readonly and shareable are checked for every field in the hierarchy, with inherited private fields included. Metadata types are refused because each type in the hierarchy must be source. Field-like events are refused because Roslyn omits their storage. A recursive link meets a pending slot, so the type clones. Interface, array and mutable collection members are never Share slots, so a type holding one still clones. Dispatch cases already return the source for a Share target. Moving the root conversion after planning lets holders share a type that is also a clone root, and the value-type root behaviour is kept.

Targeted check: one probe against the already-built generator tested whether a captured primary-constructor parameter could be shared by mistake. It is visible as a non-readonly field and the type is cloned, so there is no finding.

Tests: the new test covers a shared record, an immutable list of it, an inherited hidden counter and a recursive link. The metadata test was made stricter, not weaker. One older [field: CloneShared] test lost its meaning (M2).

Documentation: cloning.md was not updated for the new rule (M1). One constructed state shape is recorded as wontfix (M3).

Record: the build, the two affected test groups and the audit are recorded as passing. No full test run is recorded; that is left to the host and CI.

Conclusion: the design is sound, with two small fixes needed before approval.
