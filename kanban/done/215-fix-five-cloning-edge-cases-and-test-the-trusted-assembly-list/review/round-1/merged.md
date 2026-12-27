# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2540ae091185335aa9ce42415341fb2e7f423b54..8bcdaa6082498a44560bc156f850ad9b5753ed2f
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
- Location: documentation/topics/cloning.md:49

Opportunity (documentation drift). The change alters documented clone behavior but cloning.md was not edited. Trigger (produced): anyone reading the topic after this merge. (a) Line 49 says ReadOnlyDictionary is rebuilt around a new Dictionary; it now wraps the clone of the wrapped dictionary, keeping its type and comparer. (b) Lines 75-76 say a reference-assembly type is accepted only when every property is an auto-property and every method is compiler-generated. The planner now reads the matching implementation image (obj ref/refint, or NuGet ref/<tfm> to lib/<tfm>) and applies the private-field check. Without that image, a non-framework, non-record class is always TWSG002, while framework types and records keep the old shape check. (c) The Constructors list (lines 102-104) does not say that a single-parameter constructor taking the same type is never chosen, or that a type with only such a constructor is TWSG002. (d) Line 34 says each instance field is assigned, and only the ObservableCollection note and the implementation-assembly bullet mention subscribers; field-like event subscribers are never copied. Impact: users get wrong advice on when ProduceReferenceAssembly=false is needed. Fix: edit those four places in cloning.md. In the same pass, correct the Design sentence in source/timewarp-state/features/cloning/clone-map.cs that says the cloner inserts an instance before copying its members; immutable collections, frozen collections and ReadOnlyDictionary register afterwards. Recurrence: judgment only; no executable check proposed.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-planner.metadata.cs:252

Opportunity. ReadImplementation has two path layouts, and only the project layout (ref/X.dll to X.dll) is tested. The NuGet branch (ref/<tfm>/X.dll to lib/<tfm>/X.dll) has no test. I read the path arithmetic and it looks correct. Trigger: a later edit to that branch. Impact: a mistake there returns null silently, and plain DTO classes from such a package become TWSG002 with a misleading ProduceReferenceAssembly hint. Fix: let the test driver place the reference and implementation in ref/net11.0 and lib/net11.0, and add one case to state-clone-shape-metadata-tests.cs that expects the hidden field to be named. If no org package ships a ref folder, deleting the branch is also acceptable. Recurrence: that test. The line number is approximate; the branch is the else-if on GetFileName(parent) == "ref".

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-source-generator/state-clone-planner.metadata.cs

Violation, constructed. The implementation check can be skipped on an incremental build. Trigger (constructed): a referenced project that produces a reference assembly gains only a private field on a DTO class already used in a state. Its reference assembly omits private class fields and stays identical, so MSBuild does not recompile the consumer and the generator does not run. Impact: the new field is lost from clones until the consumer is rebuilt; a clean build, such as a fresh CI checkout, reports TWSG002. This is from reading the code and known MSBuild behavior, not reproduced. The card says no org repo was found with this trigger, and test-app-contracts sets ProduceReferenceAssembly=false. Fix if ever needed: make the consumer's compile depend on the implementation image, or keep ProduceReferenceAssembly=false on DTO projects. Recurrence: none proposed. Wontfix rationale: constructed trigger, recorded once; it does not block and comes with the card's choice to read the implementation assembly.

## Reviewer summary

Round 1 review of task 215 at 8bcdaa60. All six card items are implemented as the card asks, and I found no correctness bug. The walk still needs a fix pass for two small open findings.

M1 (suggestion): documentation/topics/cloning.md was not updated and now contradicts the generator on ReadOnlyDictionary, reference assemblies, copy constructors and event subscribers. M2 (nit): the new NuGet ref/<tfm> to lib/<tfm> lookup has no test. M3 (nit, wontfix, constructed trigger): adding only a private field to a referenced DTO class does not change its reference assembly, so an incremental build can skip the new check. A clean build catches it.

I read the diff, the surrounding planner code, the related tests and the recorded results. I ran no build, tests or audit, and no targeted command was needed. The recorded results show a clean 37-project build, 28 + 1 + 10 targeted tests passing, and an audit with zero failures and four warnings. They do not record a full test run, so CI has to cover the other generator suites. The implementer's restatement matches the task, so no misread was recorded. I added a Review section to work.md and changed nothing else.

## Reviewer detail

fix pass needed for open findings M1, M2
