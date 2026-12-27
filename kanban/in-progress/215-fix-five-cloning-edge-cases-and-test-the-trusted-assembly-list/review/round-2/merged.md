# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8bcdaa6082498a44560bc156f850ad9b5753ed2f..8eb2e81e44ac9adbdddc71cd55c810a01ed9dc76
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
- Location: documentation/topics/cloning.md:52

Opportunity (documentation drift). cloning.md contradicted the generator on ReadOnlyDictionary, reference assemblies, copy constructors and event subscribers, and the CloneMap Design region gave the wrong registration order. Fixed: line 34 says subscribers to field-like events are skipped, line 52 says the wrapped dictionary is cloned and wrapped, lines 74-78 describe the implementation lookup and the TWSG002 fallback, and line 100 says same-type single-parameter constructors are skipped. The clone-map.cs Design region now says immutable collections, frozen collections and ReadOnlyDictionary register after they are built. I checked each statement against the planner code.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-state-source-generator-tests/state-clone-shape-metadata-tests.cs:33

Opportunity. The NuGet ref/<tfm> to lib/<tfm> branch of ReadImplementation had no test. Fixed: the test driver can place the reference path in ref/net11.0 and the implementation in lib/net11.0, and the hidden-field case runs for both layouts. If the lookup returned null, the message would say the implementation could not be inspected and would not name private field 'Hidden', so the test fails when the branch breaks.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-planner.metadata.cs:166

Violation, constructed. The implementation check can be skipped on an incremental build. Trigger (constructed): a referenced project that produces a reference assembly gains only a private field on a DTO class already used in a state, so its reference assembly stays identical and the consumer is not recompiled. Impact: clones lose the new field until the consumer is rebuilt; a clean build reports TWSG002. Fix if ever needed: make the consumer's compile depend on the implementation image, or set ProduceReferenceAssembly=false on DTO projects. Recurrence: none proposed. Wontfix rationale: constructed trigger, recorded once; it does not block and comes with the card's choice to read the implementation assembly.

## Reviewer summary

Round 2 review of task 215 at 8eb2e81e, covering the fix pass since 8bcdaa60. Both open findings are fixed, I found nothing new, and no finding is open.

M1: cloning.md now matches the generator on ReadOnlyDictionary, reference assemblies, copy constructors and event subscribers. The CloneMap design note now gives the right registration order. M2: the hidden-field metadata test now also runs with a ref/net11.0 and lib/net11.0 layout and expects the private field to be named. M3 stays wontfix: an incremental build can miss a private field added to a referenced DTO class, but a clean build reports it.

I read the fix delta, the planner code the guide describes and the recorded results. I ran no build, tests or audit, and no targeted command was needed. The implementer recorded a clean build, 11 of 11 metadata tests passing, and an audit with zero failures and four warnings. No full test run is recorded, so CI has to cover the other suites.

I added the round 2 result and the final disposition (accepted-exceptions, because of M3) to work.md and left it unstaged. The implementer's restatement matches the task, so I recorded no misread. The branch was 4 commits behind master when I checked, without a fetch.
