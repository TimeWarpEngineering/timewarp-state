# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 97f02baee62083f791c8e71a16ec3c6a7020a71d..a141e0f271c1c2356bc9b8ea5c32efb82940135e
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
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-planner.construction.cs:206

Opportunity. The emitter merge left redundant constructor selection behind. accessibleMethodSymbol is now read only in `methodSymbol ?? accessibleMethodSymbol ?? candidates...` at line 212, so it matters only when methodSymbol is null. The `methodSymbol is not null && IsAccessible(methodSymbol) ? methodSymbol` arm and the final `: null` arm can no longer affect the result. Trigger (produced): every call to TryEmitConstruction for a type with a parameterless constructor. Impact: no wrong output, but a nested conditional suggests a distinction the code no longer makes, on a card whose job is to delete redundant planner code (RR-clone-08). Fix: delete accessibleMethodSymbol and select once, for example `methodSymbol ?? candidates.OrderByDescending(IsAccessible).ThenBy(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length).FirstOrDefault()`. This keeps the order: parameterless of any accessibility, then accessible with the fewest parameters, then any with the fewest parameters. Recurrence: none proposed; the golden file and the constructor shape tests check that the output is unchanged.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-case-request.cs:6

Opportunity. The Design region of CaseRequest still explains Depth, but this change removed the Depth member from the type. Trigger (produced): reading this file, where the sentence names something the type does not have. Impact: a Design region is an intent source, and this one describes logic owned by MaterializeDispatches. Fix: keep only the Guard sentence here, and move the depth sentence to the Design region of state-clone-planner.emit.cs, where the sort computes it. Recurrence: none proposed.

## Reviewer summary

Round 1 reviewed a141e0f2 against the task card, the implementer's goal restatement and the RR-clone-07 and RR-clone-08 evidence. I found no behavior change and no bug. The new CollectionKind table matches the old enum, catalog entries, case lists, predicates and constructor arguments for every kind. The merged constructor emitter picks the same constructor and keeps the accessor fallback. The restatement matches the task, so there is no misread to record.

Two small leftovers are open. M1 (suggestion): the merge left an unreachable selection branch in TryEmitConstruction. M2 (nit): a Design sentence describes a Depth member that this change removed.

I ran no build, test or audit, and no targeted command. The recorded results cover the change, including the golden clone comparison. Two generator test files, state-clone-correctness-record-tests.cs and state-clone-shape-metadata-tests.cs, are recorded as awaiting CI, so CI must be green before merge. I added a review note to the Results section of work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
