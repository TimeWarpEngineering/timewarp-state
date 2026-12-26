# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bc4af7cf34b68a0a3f1467616d5d9977b8c66635..ff508d1dab02524f3d717cbc904e1cfa835eb681
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-state-source-generator/emitters/dispatch-method-emitter.cs:7

Opportunity. This change makes two Design regions untrue. dispatch-method-emitter.cs:7-8 and catalog-emitter.cs:6-7 say the emitted text is the pre-142 generator's, byte for byte. Trigger (produced): any Action with a nullable reference parameter now emits `string? Name` in the dispatch method and `Get<string?>` in the catalog executor, where the pre-142 text had no `?`. Impact: Design regions count as intent evidence, so a later reader could treat the `?` as a regression and remove it. The parser's Design region also does not say why ActionParameterModel.Type and TypeOfName use different formats. Fix: add the exception to both emitter Design regions (nullable reference parameters keep their `?` since task 192), and add one line to the Design region of action-set-constructor-parser.cs: Type keeps the reference `?` for signatures, TypeOfName does not because typeof(string?) does not compile. Recurrence: the test in M2 pins the behavior.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-state-source-generator-tests/action-set-method-generator-tests.cs:232

Opportunity. The catalog side of this change has no test. ActionParameterModel.Type also feeds catalog-emitter.cs:136, so a [CatalogAction] with a `string?` parameter now emits `ActionCatalogArguments.Get<string?>(...)`. The new test's Action is not cataloged, and the only nullable parameter in the catalog tests is `System.Guid?`, a value type. Trigger (produced): a cataloged Action with a nullable reference parameter. Reading the code, the output is correct today. Impact: if someone later merges the two formats, the catalog would emit `typeof(string?)`, which does not compile and is the hazard the task names, and no test would fail. Fix: add a case to action-catalog-source-generator-tests.cs with a [CatalogAction] Action that has a `string?` constructor parameter and a required `string?` member. Assert that the output contains `typeof(string)` and `Get<string?>(`, and that the compilation succeeds. Recurrence: that test.

### M3 — Severity: nit — Status: fixed

- Location: kanban/in-progress/192-keep-the-question-mark-on-nullable-parameters-of-generated-action-methods/work.md:29

Opportunity. The recorded results said the new regression test compiled in the build and that CI runs it, but not that anyone had run it. Suspected bug: the new test might fail when run. I ran one targeted command to check: `dotnet fixie timewarp-state-source-generator-tests --configuration Release --no-build --tests '*Given_Nullable_Constructor_Parameter_And_Required_Member'`. Result: 1 passed. Fixed by recording the command and result under Results in work.md.

## Reviewer notes

Reviewed the full branch diff, the task spec, the goal restatement, the recorded results, and every consumer of ActionParameterModel.Type and TypeOfName.

Correctness: both signature paths (constructor parameters and required members) use FullyQualifiedFormat plus IncludeNullableReferenceTypeModifier. The dispatch emitter writes `#nullable enable`, so the annotation is legal there. TypeOfName is unchanged. Type also reaches the catalog executor as the type argument of ActionCatalogArguments.Get<T>; that file also enables nullable, and Get<string?> behaves the same at run time. The manifest and the input schema use TypeOfName, so they do not change. Same-signature detection compares symbols, not text, so it is unaffected. The golden files contain no nullable reference parameters, so they should not change.

Test: the new test checks the signature text, that the output compiles, and that CS8625 is absent. I ran that one test and it passed.

Scope: the change stays within what the card names, and the restatement matches the task.

Conclusion: the fix is correct. Two suggestions are open: outdated Design regions (M1) and missing catalog coverage (M2). The missing test-run record (M3) is fixed.
