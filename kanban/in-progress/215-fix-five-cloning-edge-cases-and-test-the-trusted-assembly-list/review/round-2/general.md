# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8bcdaa6082498a44560bc156f850ad9b5753ed2f..8eb2e81e44ac9adbdddc71cd55c810a01ed9dc76
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/topics/cloning.md:52

Opportunity (documentation drift). cloning.md contradicted the generator on ReadOnlyDictionary, reference assemblies, copy constructors and event subscribers, and the CloneMap Design region gave the wrong registration order. Fixed: line 34 says subscribers to field-like events are skipped, line 52 says the wrapped dictionary is cloned and wrapped, lines 74-78 describe the implementation lookup and the TWSG002 fallback, and line 100 says same-type single-parameter constructors are skipped. The clone-map.cs Design region now says immutable collections, frozen collections and ReadOnlyDictionary register after they are built. I checked each statement against the planner code.

### M2 — Severity: nit — Status: fixed

- Location: tests/timewarp-state-source-generator-tests/state-clone-shape-metadata-tests.cs:33

Opportunity. The NuGet ref/<tfm> to lib/<tfm> branch of ReadImplementation had no test. Fixed: the test driver can place the reference path in ref/net11.0 and the implementation in lib/net11.0, and the hidden-field case runs for both layouts. If the lookup returned null, the message would say the implementation could not be inspected and would not name private field 'Hidden', so the test fails when the branch breaks.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-source-generator/state-clone-planner.metadata.cs:166

Violation, constructed. The implementation check can be skipped on an incremental build. Trigger (constructed): a referenced project that produces a reference assembly gains only a private field on a DTO class already used in a state, so its reference assembly stays identical and the consumer is not recompiled. Impact: clones lose the new field until the consumer is rebuilt; a clean build reports TWSG002. Fix if ever needed: make the consumer's compile depend on the implementation image, or set ProduceReferenceAssembly=false on DTO projects. Recurrence: none proposed. Wontfix rationale: constructed trigger, recorded once; it does not block and comes with the card's choice to read the implementation assembly.

## Reviewer notes

Reviewed the fix delta 8bcdaa60..8eb2e81e: cloning.md, the clone-map.cs Design region, the generator test driver and the metadata shape tests. I compared each changed guide statement with the metadata, construction, collections and symbols parts of the planner, and they agree. The new NuGet case exercises the ref/<tfm> to lib/<tfm> branch and would fail if that lookup returned null. The beta.11 migration and release notes still give the older reference-assembly rule, but they describe a past release, so I raised no finding. The recorded results cover the delta: a clean build, 11 of 11 metadata cases and an audit with zero failures. Conclusion: M1 and M2 are fixed, M3 stays wontfix, and there are no new findings.
