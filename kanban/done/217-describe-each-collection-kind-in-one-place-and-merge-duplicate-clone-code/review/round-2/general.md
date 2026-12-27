# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a141e0f271c1c2356bc9b8ea5c32efb82940135e..a2673a9f309b7470ef8d110f1a5bc2f0075bb3dc
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-source-generator/state-clone-planner.construction.cs:205

Opportunity. The emitter merge left redundant constructor selection behind: accessibleMethodSymbol and its nested conditional could no longer affect the result. Fixed in bd5bc21e: one selection takes the parameterless constructor of any accessibility, else orders by accessible first and then by fewest parameters. The LINQ ordering is stable, so ties resolve to the same constructor as before, and the null case still reports the same problem text.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-state-source-generator/state-clone-case-request.cs:6

Opportunity. The Design region of CaseRequest described a Depth member this change removed. Fixed in bd5bc21e: the sentence moved to the Design region of state-clone-planner.emit.cs, where MaterializeDispatches computes the depth while sorting. The CaseRequest region now describes only Guard, which the type still has.

## Reviewer notes

Reviewed the delta from 33036c7f to a2673a9f: three source files plus work.md. Compared the old and new constructor selection for each case: an accessible or inaccessible parameterless constructor, accessible constructors with parameters, only inaccessible constructors, and no candidates. The chosen constructor, its arguments and the accessor fallback are the same in all of them. The moved Design sentence matches the sorting code in MaterializeDispatches. No test or golden file changed anywhere on the branch, so no check was weakened. The recorded results cover the fix. M1 and M2 are fixed and there are no new findings.
