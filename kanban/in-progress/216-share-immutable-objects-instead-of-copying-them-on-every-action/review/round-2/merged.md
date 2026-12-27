# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8c26e0b384036d61929b290b22a52f71c359eeff..707d1636b05f1063ab9b52ebb9660d2a29809ef0
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/cloning.md:40

Opportunity (documentation drift). The 'What is copied' section did not mention the new sharing rule and said all records are copied field by field. Fixed in 15803bac: the document now states the same-compilation, readonly and shareable-field requirements, lists what still clones (recursive types, instance events, ignored or [CloneShared] members, types or bases from other assemblies), says when to use [CloneShared], and limits the field-by-field sentence to records that need a copy. The text agrees with CanShareSealedObject.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-state-tests/cloning/generated-clone-shape-fixtures.cs:257

Opportunity. The empty sealed Clock fixture was shared automatically, so Share_Auto_Property_Marked_With_Field_Target_CloneShared passed even if the attribute were ignored. Fixed in 15803bac: Clock now has `public int Ticks { get; set; }`, whose backing field is not readonly, so the type clones unless [field: CloneShared] on FieldSharedHolder.SharedClock is honoured. ClockState ignores its clock field and is unaffected.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-planner.cs:73

Violation, constructed. A state whose type is on the always-shared list is registered with a clone that returns the same instance, so rollback would silently do nothing instead of failing loudly. Trigger (constructed): a concrete State<T> that also implements IComparer, IEqualityComparer or IServiceProvider; round 1 searched the org's master checkouts and found none. Fix if it ever becomes real: call Fail for a Share slot with RegisterState instead of giving it an identity method. Recurrence: a generator test with a state that implements IComparer. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 review of task 216 at 707d1636. Both open findings from round 1 are fixed, I found nothing new, and no finding is open.

The delta since round 1 is one documentation edit, one test fixture edit and the implementer's record. The generator source did not change.

- M1 is fixed. documentation/topics/cloning.md now says when a sealed class or record is shared, what still clones, and why types from other assemblies are excluded. I compared each statement with CanShareSealedObject and the classification order, and they agree.
- M2 is fixed. The Clock fixture now has a settable Ticks property, so it clones unless [field: CloneShared] is honoured. The same-instance assertion tests the attribute again.
- M3 stays wontfix. Its trigger is constructed, and it was recorded once in round 1.

The implementer's restatement matches the card, so there is no misread to record.

I ran no build, tests, audit or hooks, and no targeted command. The recorded results for the fix pass show a clean build, all 29 cases in the affected Fixie group passing, and an audit with zero failures and three warnings. No full test run is recorded, so that rests on the host and CI. The branch is also 4 commits behind master by local refs; I did not review it against those commits.

I added a review disposition section (accepted-exceptions) to ## Results in work.md and left it unstaged for the host.
