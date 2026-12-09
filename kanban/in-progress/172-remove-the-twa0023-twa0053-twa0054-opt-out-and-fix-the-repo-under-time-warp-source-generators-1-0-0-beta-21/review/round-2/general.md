# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** the round-1 fix delta, commit `faffcd97` ("fix: keep consumer names through the TWA0023 opt-out and address review round 1"), 89 files. I read the product diff for source, samples, tests, tools, and documentation, the updated `## Results` and `### How to validate` record, and the evidence readme delta. I opened all 25 screenshots the prompt lists.

## Summary

The fix pass reverts the stuttering names from round 1 through an internal `TypeStemIdentifierAttribute`, and each use states its reason. TimeWarp.State, DevTools, and sample 05 each declare one copy. TimeWarp.State.Blazor reads the TimeWarp.State copy through the existing `InternalsVisibleTo`. The generator emits `visibility:` again, and the golden snapshot and generator tests are back to master text. The positional record parameters are now PascalCase with the type stem. The Design-region fragments are rewritten as sentences, and the dead analyzer test file is deleted. A beta.22 release note lists the parameter renames that remain. The three failed evidence shots are re-captured and now show the interactive page. I found no new defects in the delta.

## Re-verification of round-1 findings

- **M1 (bug):** fixed. `documentation/topics/action-catalog.md:23` uses `Visibility = ActionVisibility.Both`. `CatalogActionAttribute.Visibility` and `ActionCatalogEntry.Visibility` exist again (`catalog-action-attribute.cs:41`, `action-catalog-entry.cs:61`). `render-control.md:8` names `RenderReason`, which is the property again (`timewarp-state-component.render-reasons.cs:15`). A repo-wide grep finds none of the round-1 stutter names outside `kanban/`.
- **M2 (suggestion):** fixed. `Visibility`, `visibility`, `RenderReason`, `Instance`, `SelectedDiff`, and both `Kind` properties are kept with a reasoned `[TypeStemIdentifier]`. The private struct property is now `ComponentWeakReference`. `CatalogActionFacts` matches the named argument `"Visibility"` again (`catalog-action-facts.cs:106`). The emitter writes `visibility:` (`catalog-emitter.cs:111`), which matches the constructor parameter. `release12.0.0-beta.22.md` is added and linked from `toc.yml`.
- **M3 (bug):** fixed. `should-render-test-page.png`, `should-render-state-triggers-test-page.png`, and `persistence-test-page.png` now show the interactive page: heading, render mode, child cards, and Guid and Count values. The readme lines describe what the shots show.
- **M4 (suggestion):** fixed. `ActionDiff(ActionLogEntry ActionLogEntry, …)`, the dev-cli outcome records, `ArtifactSourceWalkResult.ReleaseTargetVerdict`, and the generator models (`ActionFact`, `PersistenceFact`, `StateGraph`, `GeneratorDiagnosticInfo`, `LocationInfo`, `ActionSetAnalysis`, `ActionConstruction`, and the `*EquatableArray` members) all expose PascalCase properties. All call sites and tests were updated.
- **M5 (suggestion):** fixed. The Design regions in `timewarp-state-component.cs`, `check-complex-parameter-changed.cs`, `route-state.push-route-info.cs`, `timewarp-state-dev-tools-client-config.cs`, `state-diff.cs`, `state-tree.cs`, and `test-app-server/program.cs` read as sentences that name their member. The commented-out `app.UseHttpsRedirection()` is gone and replaced by a statement of fact. The dead test file is deleted, and the `-new.cs` Design text no longer points at it. The Weather.razor comment is restored. The tracing-component prose reads `RenderReason`.
- **M6 (suggestion):** fixed. `DisplayPreferencesState.Accent` and the `accent` `[JsonConstructor]` parameter are kept, so the stored key is `accent` again. The `SetAccent` action matches.
- **M7 (suggestion):** fixed. Results states that `source/timewarp-state-devtools` is the non-packable host app and lists its renames.
- **M8 (suggestion):** fixed. How to validate states that CI runs the e2e and packaging tests on the pull request and is the gate for them.
- **M9 (nit):** fixed. The local is `jsObjectReference` (`route-state.push-route-info.cs:55`).

## Checks on the delta that came back clean

- The internal attribute is the rule's own reasoned opt-out, which the Goal allows. It is not a suppression. Every use carries a reason string, and no `#pragma`, `[SuppressMessage]`, or severity line was added. The DevTools and sample 05 copies sit in the namespaces of their users, and no assembly with IVT from TimeWarp.State declares a second copy, so no CS0436 conflict arises.
- A restored `//` comment in a Razor `@code` block (sample 00 Weather.razor) is not reported by TWA0053. Sample 05 Home.razor, which is in the solution build, already has such comments, and the recorded build is clean.
- `NetArchExtensions.ShouldBeSuccessful(PolicyResults policyResults)` contains a local function whose parameter has the same name. C# allows a local function parameter to shadow an enclosing one, and the recorded build is clean.
- Recorded gates cover the delta: `./bin/dev build` (0 warnings, 0 errors), `dotnet build tools/dev-cli/dev.cs`, and the analyzer, source-generator, state, plus, devtools, and client-integration Fixie runs after the fix pass. The tests changed only by renaming: no assertion was weakened, and the generator test expectations returned to master text.
- Goal restatement against the task: consistent. No misread.

## Issues

None.
