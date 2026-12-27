# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8c26e0b384036d61929b290b22a52f71c359eeff..707d1636b05f1063ab9b52ebb9660d2a29809ef0
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/topics/cloning.md:40

Opportunity (documentation drift). The 'What is copied' section did not mention the new sharing rule and said all records are copied field by field. Fixed in 15803bac: the document now states the same-compilation, readonly and shareable-field requirements, lists what still clones (recursive types, instance events, ignored or [CloneShared] members, types or bases from other assemblies), says when to use [CloneShared], and limits the field-by-field sentence to records that need a copy. The text agrees with CanShareSealedObject.

### M2 — Severity: nit — Status: fixed

- Location: tests/timewarp-state-tests/cloning/generated-clone-shape-fixtures.cs:257

Opportunity. The empty sealed Clock fixture was shared automatically, so Share_Auto_Property_Marked_With_Field_Target_CloneShared passed even if the attribute were ignored. Fixed in 15803bac: Clock now has `public int Ticks { get; set; }`, whose backing field is not readonly, so the type clones unless [field: CloneShared] on FieldSharedHolder.SharedClock is honoured. ClockState ignores its clock field and is unaffected.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-source-generator/state-clone-planner.cs:73

Violation, constructed. A state whose type is on the always-shared list is registered with a clone that returns the same instance, so rollback would silently do nothing instead of failing loudly. Trigger (constructed): a concrete State<T> that also implements IComparer, IEqualityComparer or IServiceProvider; round 1 searched the org's master checkouts and found none. Fix if it ever becomes real: call Fail for a Share slot with RegisterState instead of giving it an identity method. Recurrence: a generator test with a state that implements IComparer. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta from a8632175 to 707d1636: the cloning document, the Clock fixture and the implementer's round 1 fix record. Reread the unchanged planner code, the field and hierarchy enumeration, and the classification order to check the new documentation against them.

Documentation: each new statement matches the code. Sharing needs a sealed class, source declarations through the whole hierarchy except object, no instance events, and readonly shareable fields with no ignore or [CloneShared] policy. ICloneable types are classified earlier and keep their own Clone, which the document already says.

Tests: Clock now has mutable storage, so the field-targeted attribute test depends on the attribute again. The other use of Clock, in ClockState, is an ignored field and its test is unaffected. No assertion was weakened.

Record: the build, the 29-case Fixie group and the audit are recorded as passing after the fixes, which covers this delta. No full test run is recorded; that is left to the host and CI.

Conclusion: M1 and M2 are fixed, M3 stays wontfix as a constructed trigger, and there are no new findings. The disposition is accepted-exceptions.
