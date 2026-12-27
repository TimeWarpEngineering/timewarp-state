# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 97f02baee62083f791c8e71a16ec3c6a7020a71d..a141e0f271c1c2356bc9b8ea5c32efb82940135e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-state-source-generator/state-clone-planner.construction.cs:206

Opportunity. The emitter merge left redundant constructor selection behind. accessibleMethodSymbol is now read only in `methodSymbol ?? accessibleMethodSymbol ?? candidates...` at line 212, so it matters only when methodSymbol is null. The `methodSymbol is not null && IsAccessible(methodSymbol) ? methodSymbol` arm and the final `: null` arm can no longer affect the result. Trigger (produced): every call to TryEmitConstruction for a type with a parameterless constructor. Impact: no wrong output, but a nested conditional suggests a distinction the code no longer makes, on a card whose job is to delete redundant planner code (RR-clone-08). Fix: delete accessibleMethodSymbol and select once, for example `methodSymbol ?? candidates.OrderByDescending(IsAccessible).ThenBy(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length).FirstOrDefault()`. This keeps the order: parameterless of any accessibility, then accessible with the fewest parameters, then any with the fewest parameters. Recurrence: none proposed; the golden file and the constructor shape tests check that the output is unchanged.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-state-source-generator/state-clone-case-request.cs:6

Opportunity. The Design region of CaseRequest still explains Depth, but this change removed the Depth member from the type. Trigger (produced): reading this file, where the sentence names something the type does not have. Impact: a Design region is an intent source, and this one describes logic owned by MaterializeDispatches. Fix: keep only the Guard sentence here, and move the depth sentence to the Design region of state-clone-planner.emit.cs, where the sort computes it. Recurrence: none proposed.

## Reviewer notes

Reviewed the full product diff (nine generator files) and the surrounding planner code against the card and the RR-clone-07 and RR-clone-08 evidence.

Table: compared every row with the removed enum, catalog entries, case lists, IsDictionaryKind, IsImmutableKind, HasSourceComparer and the emit switches. Metadata names, dispatch order (which sets the typedN variable names), sharing, comparer arguments, capacity arguments, builder factories and add methods all match. Catalog order changed, but matching compares exact original definitions, so order has no effect there. Every row value is a required constructor parameter, so an incomplete row does not compile. Static initialization order is safe because All is declared before the derived case lists.

Construction: traced parameterless, accessible, inaccessible and unsettable-required-member paths. The ordinary path still falls back to the constructor accessor, and the comparer path still yields to ordinary construction.

Emit: depth is computed only in the sort. The removed ICloneable name checks are covered by RememberICloneableState, and the removed Clone check is covered by the root filter. The Design sentences on output equality and cloner history are still present.

Record: Results and How to validate cover the change, with the golden clone comparison passing. Two test files are recorded as awaiting CI. No test or golden file was changed.

Conclusion: behavior is preserved. Two cleanup findings remain open, M1 and M2.
