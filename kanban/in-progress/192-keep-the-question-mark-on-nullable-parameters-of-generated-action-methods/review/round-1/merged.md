# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bc4af7cf34b68a0a3f1467616d5d9977b8c66635..ff508d1dab02524f3d717cbc904e1cfa835eb681
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-state-source-generator/emitters/dispatch-method-emitter.cs:7

Opportunity. This change makes two Design regions untrue. dispatch-method-emitter.cs:7-8 and catalog-emitter.cs:6-7 say the emitted text is the pre-142 generator's, byte for byte. Trigger (produced): any Action with a nullable reference parameter now emits `string? Name` in the dispatch method and `Get<string?>` in the catalog executor, where the pre-142 text had no `?`. Impact: Design regions count as intent evidence, so a later reader could treat the `?` as a regression and remove it. The parser's Design region also does not say why ActionParameterModel.Type and TypeOfName use different formats. Fix: add the exception to both emitter Design regions (nullable reference parameters keep their `?` since task 192), and add one line to the Design region of action-set-constructor-parser.cs: Type keeps the reference `?` for signatures, TypeOfName does not because typeof(string?) does not compile. Recurrence: the test in M2 pins the behavior.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-state-source-generator-tests/action-set-method-generator-tests.cs:232

Opportunity. The catalog side of this change has no test. ActionParameterModel.Type also feeds catalog-emitter.cs:136, so a [CatalogAction] with a `string?` parameter now emits `ActionCatalogArguments.Get<string?>(...)`. The new test's Action is not cataloged, and the only nullable parameter in the catalog tests is `System.Guid?`, a value type. Trigger (produced): a cataloged Action with a nullable reference parameter. Reading the code, the output is correct today. Impact: if someone later merges the two formats, the catalog would emit `typeof(string?)`, which does not compile and is the hazard the task names, and no test would fail. Fix: add a case to action-catalog-source-generator-tests.cs with a [CatalogAction] Action that has a `string?` constructor parameter and a required `string?` member. Assert that the output contains `typeof(string)` and `Get<string?>(`, and that the compilation succeeds. Recurrence: that test.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/192-keep-the-question-mark-on-nullable-parameters-of-generated-action-methods/work.md:29

Opportunity. The recorded results said the new regression test compiled in the build and that CI runs it, but not that anyone had run it. Suspected bug: the new test might fail when run. I ran one targeted command to check: `dotnet fixie timewarp-state-source-generator-tests --configuration Release --no-build --tests '*Given_Nullable_Constructor_Parameter_And_Required_Member'`. Result: 1 passed. Fixed by recording the command and result under Results in work.md.

## Reviewer summary

Reviewed task 192 at ff508d1d against master. The fix is correct: both places that build a parameter's signature type now keep the `?` on reference types, and the `typeof` text still uses the old format. The implementer's restatement matches the task, so there is no misread to record. A trial merge with master was clean.

Two suggestions are open, so this round asks for a fix pass. M1: the Design comments in the dispatch and catalog emitters still say the output is byte for byte the pre-142 text, which is no longer true for nullable reference parameters. M2: the change also alters catalog output (`Get<string?>`), and no test covers a cataloged action with a nullable reference parameter, which is the case where a wrong `typeof(string?)` would break compilation.

M3 is fixed: the recorded results said the new test compiled but not that it ran. I ran only that test from the existing Release build and it passed (1 passed), and I recorded the run in work.md. I did not run the build, the full test suites or the audit. The implementer recorded a clean build and a passing audit, but no full generator suite run, so CI still has to confirm the other generator tests. From reading them, the golden files contain no nullable reference parameters and should not change.

## Reviewer detail

fix pass needed for open findings M1, M2
