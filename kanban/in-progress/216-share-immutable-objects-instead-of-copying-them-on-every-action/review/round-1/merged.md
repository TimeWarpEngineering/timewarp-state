# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7bc143f563a4e62c44129706a411a0478a59a90f..8c26e0b384036d61929b290b22a52f71c359eeff
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/topics/cloning.md:47

Opportunity (documentation drift). The 'What is copied' section still says 'Records are copied field by field, not with `with`', and its list of types copied by reference does not mention the new rule. Trigger (produced): any state holding a sealed source record with only init or get-only shareable members, such as the test's `Snapshot(string Name)`, now keeps the same instance, and so does an immutable collection of them. Impact: a reader cannot tell when identity is kept, why a type from a referenced assembly is still copied, or when [CloneShared] is still needed. Fix: edit the document only. State that a sealed class or record declared in the same compilation is shared when every instance field in its hierarchy is readonly and shareable. List what still clones: recursive types, types with instance events, types with ignored or [CloneShared] members, and types from other assemblies. Qualify the records sentence to match. Recurrence: none needed beyond the existing sharing test; this is prose.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-state-tests/cloning/generated-clone-shape-fixtures.cs:257

Opportunity. An existing test lost its meaning. `Share_Auto_Property_Marked_With_Field_Target_CloneShared` (generated-clone-constructors-tests.cs) asserts that `SharedClock` keeps its identity because of `[field: CloneShared]`. Its fixture `public sealed class Clock;` is an empty sealed source class, so the new CanShareSealedObject rule shares it without the attribute. Trigger (produced): the current fixture; the assertion would pass even if the attribute were ignored. Impact: the runtime check of `[field: CloneShared]` no longer tests it. The emitted-text test with the `Stopwatch` member still covers the attribute, so this is a nit. Fix: give `Clock` a mutable member, for example `public int Ticks { get; set; }`, so that it clones unless the attribute is honoured. `ClockState` ignores its clock field, so its test is unaffected. Recurrence: the repaired test itself. Found by reading the fixture against the rule; not run.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-planner.cs:73

Violation, constructed. A state whose type is on the always-shared list is now registered with a clone that returns the same instance. The new root loop turns every Share root into `return source;`. Before, only value types got that, and a reference-type Share root had no registration, so StateCloneRegistry.Clone threw. Trigger (constructed): a concrete State<T> that also implements IComparer, IEqualityComparer or IServiceProvider, which IsShared matches before any field check. A search of the org's master checkouts for such a single-line state declaration found none. Impact: the snapshot and the live state would be one object, so rollback would silently do nothing instead of failing loudly. Fix: in the loop, call Fail for a slot with RegisterState instead of giving it an identity method. Recurrence: a generator test with a state that implements IComparer. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 1 review of task 216 at 8c26e0b3. The sharing logic is correct for the cases the card names. Two small findings are open and need a fix pass, and one constructed edge case is recorded as wontfix.

What the change does: a sealed source class is shared when every type in its hierarchy is source, it has no instance events, and every instance field is readonly and shareable. Recursive types still clone, because a pending slot is not a Share slot. Types from metadata still clone. Shared roots get an identity Clone method after planning.

The implementer's restatement matches the card, so there is no misread to record. The measurement the card asked for is in the Notes, with its limits stated.

Open findings:
- M1: documentation/topics/cloning.md still says records are copied field by field and does not mention the new sharing rule.
- M2: an existing [field: CloneShared] runtime test no longer proves the attribute works, because its Clock fixture is now shared anyway.

Targeted check: I suspected that a captured primary-constructor parameter was hidden mutable storage the planner could not see. I ran one throwaway probe outside the repo with `dotnet run src/probe.cs`, against the already-built generator DLL. I ran it twice, the second time without binding the compilation first. Roslyn lists the field as `<count>P`, not readonly, and the generator clones that type, so the suspicion was wrong. The probe folder is deleted.

I did not run the build, tests, audit or hooks. The recorded results cover the build, the two affected Fixie groups and the audit. They do not record a full test run, so that rests on the host and CI. I read the other clone tests for assertions the new sharing would break and found none.

I changed no files. The review disposition is not in ## Results yet because findings are still open.

## Reviewer detail

fix pass needed for open findings M1, M2
