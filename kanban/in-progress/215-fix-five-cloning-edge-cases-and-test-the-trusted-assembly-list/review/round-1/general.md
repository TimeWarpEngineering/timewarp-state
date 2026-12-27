# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2540ae091185335aa9ce42415341fb2e7f423b54..8bcdaa6082498a44560bc156f850ad9b5753ed2f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/topics/cloning.md:49

Opportunity (documentation drift). The change alters documented clone behavior but cloning.md was not edited. Trigger (produced): anyone reading the topic after this merge. (a) Line 49 says ReadOnlyDictionary is rebuilt around a new Dictionary; it now wraps the clone of the wrapped dictionary, keeping its type and comparer. (b) Lines 75-76 say a reference-assembly type is accepted only when every property is an auto-property and every method is compiler-generated. The planner now reads the matching implementation image (obj ref/refint, or NuGet ref/<tfm> to lib/<tfm>) and applies the private-field check. Without that image, a non-framework, non-record class is always TWSG002, while framework types and records keep the old shape check. (c) The Constructors list (lines 102-104) does not say that a single-parameter constructor taking the same type is never chosen, or that a type with only such a constructor is TWSG002. (d) Line 34 says each instance field is assigned, and only the ObservableCollection note and the implementation-assembly bullet mention subscribers; field-like event subscribers are never copied. Impact: users get wrong advice on when ProduceReferenceAssembly=false is needed. Fix: edit those four places in cloning.md. In the same pass, correct the Design sentence in source/timewarp-state/features/cloning/clone-map.cs that says the cloner inserts an instance before copying its members; immutable collections, frozen collections and ReadOnlyDictionary register afterwards. Recurrence: judgment only; no executable check proposed.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-state-source-generator/state-clone-planner.metadata.cs:252

Opportunity. ReadImplementation has two path layouts, and only the project layout (ref/X.dll to X.dll) is tested. The NuGet branch (ref/<tfm>/X.dll to lib/<tfm>/X.dll) has no test. I read the path arithmetic and it looks correct. Trigger: a later edit to that branch. Impact: a mistake there returns null silently, and plain DTO classes from such a package become TWSG002 with a misleading ProduceReferenceAssembly hint. Fix: let the test driver place the reference and implementation in ref/net11.0 and lib/net11.0, and add one case to state-clone-shape-metadata-tests.cs that expects the hidden field to be named. If no org package ships a ref folder, deleting the branch is also acceptable. Recurrence: that test. The line number is approximate; the branch is the else-if on GetFileName(parent) == "ref".

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-source-generator/state-clone-planner.metadata.cs

Violation, constructed. The implementation check can be skipped on an incremental build. Trigger (constructed): a referenced project that produces a reference assembly gains only a private field on a DTO class already used in a state. Its reference assembly omits private class fields and stays identical, so MSBuild does not recompile the consumer and the generator does not run. Impact: the new field is lost from clones until the consumer is rebuilt; a clean build, such as a fresh CI checkout, reports TWSG002. This is from reading the code and known MSBuild behavior, not reproduced. The card says no org repo was found with this trigger, and test-app-contracts sets ProduceReferenceAssembly=false. Fix if ever needed: make the consumer's compile depend on the implementation image, or keep ProduceReferenceAssembly=false on DTO projects. Recurrence: none proposed. Wontfix rationale: constructed trigger, recorded once; it does not block and comes with the card's choice to read the implementation assembly.

## Reviewer notes

Reviewed master..8bcdaa60 against the card, the implementer restatement, the surrounding planner partials, CloneMap, both state bases, the related tests and the recorded results.

RR-clone-01: the same-type, single-parameter filter runs before every constructor choice, ignores nullability and works for constructed generics. Accessible and private copy constructors are both tested.

RR-clone-02: every immutable and frozen branch that registers late now looks in the map again before adding. The inner traversal finishes the collection and the outer one returns that instance, so identity holds. ImmutableList and FrozenDictionary cycles are tested; the other branches share the same helper.

RR-clone-03: the implementation image must match the reference identity and must not itself be a reference assembly. I/O and bad-image errors fall back to the shape check. A plain non-framework class with no implementation image is now TWSG002. That is stricter than before, but it is recorded in Notes and matches the card's statement that a reference assembly cannot prove nothing is missing. The NuGet layout branch is untested (M2), and an incremental build can skip the check (M3).

RR-clone-04: the wrapped dictionary is read through an accessor and cloned by the existing IDictionary dispatch. The comparer, the wrapped type and aliasing survive, and a cycle through the values resolves through the second lookup.

RR-clone-05: behavior is unchanged and the Design text is now correct.

RR-clone-09: only the two named assemblies are trusted, and the new test covers every declared instance field of both bases.

No test was weakened. The metadata hierarchy test now supplies an implementation image because the rule changed, and a new test covers the missing-image case. The recorded results cover the changed behavior but not a full test run, which is left to CI. The remaining gap is documentation drift in cloning.md (M1). No bugs found.
