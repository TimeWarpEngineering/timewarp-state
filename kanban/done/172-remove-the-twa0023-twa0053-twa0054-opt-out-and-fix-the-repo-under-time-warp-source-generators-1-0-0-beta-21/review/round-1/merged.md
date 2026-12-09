# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general (one reviewer, four slice reads merged)

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 6 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: documentation/topics/action-catalog.md:23, documentation/topics/render-control.md:8
- Description: The shipped docs use names this change removed. `[CatalogAction(... Visibility = ActionVisibility.Both)]` no longer compiles, because the property is now `VisibilityActionVisibility`. render-control.md names a `RenderReason` property, which is now `RenderReasonRenderReasonCategory`.
- Suggestion: Resolve this with M2. Reverting the two names through the TWA0023 reasoned opt-out makes the docs correct again. If the renames stay, update both docs and add a release note.
- Source: general
- Disposition notes: Fixed with M2. `Visibility` and `RenderReason` are back, so action-catalog.md and render-control.md compile as written. A release note lists the renames that stay.

### M2 — Severity: suggestion — Status: open
- File: catalog-action-attribute.cs:40, ActionCatalogEntry, timewarp-state-component.cs (RenderReason), DevTools state-tree.cs / state-diff.cs / inspector-view.cs
- Description: The renames produce stuttering names on shipped authoring API:
  - `VisibilityActionVisibility`
  - `RenderReasonRenderReasonCategory`
  - `InstanceActionReferenceComparer`
  - `TimeWarpStateComponentReferenceWeakReference`
  - `SelectedDiffActionDiff`
  - `KindValueKind`
  - `KindChangeKind`

  Results lists them, so the Goal is met. But the opt-out exists for exactly these names. Nothing here is serialized, so the argument for the opt-out is API ergonomics, not wire compatibility. There is no release note for these breaking renames: release notes stop at beta.19, and the version is 12.0.0-beta.21.
- Suggestion: Keep at least `Visibility` and `RenderReason` through the reasoned opt-out, and list them in Results. Add a release note for any rename that stays.
- Source: general
- Disposition notes: Fixed. `Visibility` (attribute, entry, and the `visibility` constructor argument), `RenderReason`, `Instance`, `SelectedDiff`, and both `Kind` properties are kept through `[TypeStemIdentifier("reason")]`, using an internal copy of the attribute. The private Subscription property is now `ComponentWeakReference`. The golden snapshot matches master. `documentation/release-notes/release12.0.0-beta.22.md` lists the parameter renames that stay.

### M3 — Severity: bug — Status: open
- File: evidence/should-render-test-page.png, evidence/should-render-state-triggers-test-page.png, evidence/persistence-test-page.png, evidence/readme.md
- Description: The two ShouldRender gate shots have an empty content area, but the readme says they show the page headings. persistence-test-page.png is the static prerender with a blank Guid and Count, but the readme says it shows "the Purple count". The pages themselves work: should-render-test.png, render-triggers-test.png, and purple-counter.png show them rendered. These three files are failed captures that the record presents as passing.
- Suggestion: Re-capture them after the interactive render finishes (wait for the heading or a child card), or correct the readme lines.
- Source: general
- Disposition notes: Fixed. All three shots were captured again after the interactive render finished, and the readme lines now describe what they show.

### M4 — Severity: suggestion — Status: open
- File: inspector-view.cs:37 (`ActionDiff`), tools/dev-cli/endpoints/workflow/artifact-source-walk.cs:34, ci-artifact-service.cs, release-git-gate.cs, generator emitter models
- Description: Several positional record parameters were renamed to lowerCamel names, so the records now expose camelCase public properties:
  - `ActionDiff.actionLogEntry`
  - in the dev-cli records: `releaseTargetVerdict`, `locateRunStatus`, `downloadArtifactStatus`, `ciRunSummary`, `tagPinStatus`, `ancestorCheckStatus`
  - in the generator emitter models: `equatableArray`
- Suggestion: Use PascalCase names that keep the type stem (`EntryActionLogEntry`, `ReleaseTargetVerdict`).
- Source: general
- Disposition notes: Fixed. The positional parameters are PascalCase and end with the type stem: `ActionDiff.ActionLogEntry`, the dev-cli outcome records (`ReleaseTargetVerdict`, `LocateRunStatus`, `DownloadArtifactStatus`, `CiRunSummary`, `TagPinStatus`, `AncestorCheckStatus`), and the generator models (`PermissionsEquatableArray`, `TypeHeadersEquatableArray`, `ArgumentsEquatableArray`, `DiagnosticsEquatableArray`, `EntriesEquatableArray`, `StatesEquatableArray`, `ActionsEquatableArray`, `ParametersEquatableArray`, `DispatchMethodsEquatableArray`, `LocationInfo`, `LinePositionSpan`, `ConstructorMethodSymbol`, `StateNamedTypeSymbol`, `ActionConstruction`, and the `ActionFact`, `PersistenceFact`, and `StateGraph` members).

### M5 — Severity: suggestion — Status: open
- File: timewarp-state-component.cs, check-complex-parameter-changed.cs, route-state.push-route-info.cs, timewarp-state-dev-tools-client-config.cs:11-16, state-diff.cs:11-24, state-tree.cs:10-17, test-app-server/program.cs, sample-06 tracing-component.cs:7, state-read-only-public-properties-analyzer-tests.cs, sample-00 Weather.razor
- Description: Many comments moved into regions are now detached fragments:
  - Some name parameters that no longer exist ("app is null.").
  - Commented-out code (`// app.UseHttpsRedirection();`) now sits in a file header.
  - The rename rewrote prose in tracing-component.cs.
  - A dead, commented-out test file was collapsed into fragments.
  - The Weather.razor comment was deleted rather than moved.
- Suggestion: Rewrite each fragment as a sentence that names its member. Drop the commented-out code and the `<paramref>` leftovers. Delete the dead test file.
- Source: general
- Disposition notes: Fixed. The Design regions of the component, check-complex-parameter-changed, push-route-info, client-config, state-diff, state-tree, and test-app program.cs now read as sentences that name their member. The commented-out code and the paramref leftovers are gone. The dead analyzer test file is deleted. The Weather.razor comment is restored. The tracing-component prose reads `RenderReason` again.

### M6 — Severity: suggestion — Status: open
- File: samples/05-persistence/.../display-preferences-state.cs:~18
- Description: `Accent` became `AccentAccentKind`, so the local-storage key changes from `accent` to `accentAccentKind`. Saved preferences silently reset to Slate. The Goal restatement keeps a wire-contract name only with the reasoned opt-out, and a persisted storage key is a wire contract.
- Suggestion: Keep `Accent` and the `accent` parameter through the opt-out, and list it.
- Source: general
- Disposition notes: Fixed. `Accent` and `accent` are kept through `[TypeStemIdentifier]`, so the storage key is still `accent`.

### M7 — Severity: suggestion — Status: open
- File: DevTools inspector-view-helper.cs, dev-tools-ingest-cors.cs, inspector-view.cs:39, inspector-log.cs, inspector-manifest.cs, span-ingest-endpoint.cs, manifest-ingest-endpoint.cs
- Description: These public parameter renames are missing from the Results list of shipped renames. They are named-argument breaks only.
- Suggestion: List them, or state that only public types of the DevTools host app are tracked.
- Source: general
- Disposition notes: Fixed. Results states that `source/timewarp-state-devtools` is the host app (`IsPackable` false) and lists its parameter renames.

### M8 — Severity: suggestion — Status: open
- File: task.md `### How to validate`
- Description: The record omits `test-app-end-to-end-tests` (73 test-app files changed, plus a `[Parameter]` rename) and `timewarp-state-packaging-tests`. CI runs e2e, so the merge gate covers it, but the record does not say so.
- Suggestion: Record those runs, or say that CI's e2e job is the gate.
- Source: general
- Disposition notes: Fixed. How to validate states that CI runs the e2e and packaging tests on the pull request, and that CI is the gate for them.

### M9 — Severity: nit — Status: open
- File: source/timewarp-state-plus/features/routing/route-state/route-state.push-route-info.cs:55
- Description: The local `JSObjectReference` is PascalCase.
- Suggestion: Rename it to `jsObjectReference`.
- Source: general
- Disposition notes: Fixed. The local is now `jsObjectReference`.

## Duplicates / conflicts

- Three slice reads flagged the `VisibilityActionVisibility` rename. They are collapsed into M2, and the doc breakage is split out as M1 because that half is a defect, not a judgment call.
- Two slice reads flagged the comment fragments in different slices. They are collapsed into M5.
- Two slice reads flagged the camelCase record properties (DevTools, and dev-cli and the generator). They are collapsed into M4.

## Checks that came back clean

- `.editorconfig`: the three `severity = none` lines are gone. The only addition is `TWA0053.allowed_prefixes = <auto-generated,ReSharper`, which is documented and which the Goal names. `.timewarp/suppression-baseline.json` drops TWA0023, TWA0053, and TWA0054. No new `#pragma`, `[SuppressMessage]`, `Skip`, or severity line. The emitted `#pragma warning disable CS1591` lines in the generator are pre-existing text, reached through a renamed local.
- Generator emitted text: unchanged apart from the intended `visibility:` to `actionVisibility:`. `golden/counter.verified.txt` changes only those three lines, and Results states why.
- Analyzer ids, messages, and descriptors are unchanged. EventId name strings keep their old values, including the two existing mismatches that Results records. Log templates, routes, JS identifiers, storage keys, activity and meter names, and dev-cli or git argument lists are unchanged.
- DevTools renamed records (`StateTree`, `StateDiff`, `ActionDiff`) are not serialized. The ingest DTOs kept their properties.
- Tests: assertion counts, expected values, and `WithSpan` positions are unchanged. No test was skipped or deleted.
- Goal restatement against the task: consistent. No misread.

## Evidence

All 43 listed screenshots were opened and judged as product pages. I also opened four route-named shots (`wasm-weather-forecasts.png`, `server-side-persistence.png`, `render-triggers-test.png`, `should-render-test.png`) to compare against them.

| File | Judgment |
|------|----------|
| evidence/weather.png | Sample 00 `/weather`. The title "Weather" matches, but the page stays on "Loading...". Results records the cause: `blazor.web.js` returns 404 when the app runs with `--no-build`. That is an environment problem, not this diff. |
| evidence/page.png | Sample 05 home, "Two stores, one pipeline". Title, cards, and copy are coherent. |
| evidence/count-only-card.png | "Count only" render-trigger card. Copy matches the state shown. |
| evidence/every-change-card.png | "Every change" subscribe card. Fine. |
| evidence/guarded-child.png | "Guarded child", primitive check. ParameterChanged with detail "Parameter 'Label' changed" on first paint, which matches the footnote. |
| evidence/open-child.png | "Open child". Fine. |
| evidence/reference-filter-child.png | "Reference filter". Fine. |
| evidence/text-filter-child.png | "Text filter". Detail "Null value change" on first paint, which matches the footnote. |
| evidence/diff-panel.png | DevTools Diff tab, IncrementCount, with Count 1→4 and Label north→south. The renamed `KindChangeKind` and `RootNode` render correctly. |
| evidence/folded-state-node.png | DevTools State tab tree, CounterState {2}. Fine. |
| evidence/state-diff-view.png | Diff rows. Fine. |
| evidence/state-tree-view.png | Tree rows Count 4 and Label south. Fine. |
| evidence/timewarp-page-render-notifier.png | Test app home shell. The notifier renders no markup, as stated. |
| evidence/custom-input.png | Custom Input Test, Amount 10. Fine. |
| evidence/clonable-page.png | IClonable Test Page, static render. Heading and copy match. |
| evidence/counter-page.png | Counter Page, both counters at 3. The "incremented by 5" copy is existing product text. |
| evidence/purple-counter.png | Persistence page with the Purple (Local) block, interactive. Fine. |
| evidence/active-actions-page.png | Active Actions Page. Fine. |
| evidence/cachable-weather-forecasts-page.png | Cacheable Weather, before fetch. Matches the "Act: Load the Page" asserts. |
| evidence/change-route-page.png | Change Route Page. Fine. |
| evidence/clone-test-page.png | Deep Clone Test Page, "Not run". Fine. |
| evidence/event-stream-page.png | Event Stream Page. Fine. |
| evidence/go-back-page.png | Go Back Page. Fine. |
| evidence/java-script-interop-page.png | JavaScript Interop Test. Fine. |
| evidence/persistence-test-page.png | **M3.** Static prerender: Guid and Count blank, no buttons. The readme claims "the Purple count". |
| evidence/reset-store-page.png | Reset Store Page. Fine. |
| evidence/server-side-persistence-test-page.png | Server Side Persistence heading as the readme claims. Values are blank at capture. server-side-persistence.png shows the populated page. |
| evidence/throw-exception-page.png | Exception Page. Fine. |
| evidence/wasm-weather-forecasts-page.png | Wasm Weather, interactive, but "Loading..." (the same in wasm-weather-forecasts.png). The diff touches this path only with renames. The client HttpClient targets localhost:7011, but the evidence host served 127.0.0.1:5058. Treated as environment, not a finding. |
| evidence/child-component-with-counter-state-render-trigger.png | Child with registered RenderTriggers. Fine. |
| evidence/child-component-with-counter-state-subscription.png | Child with no RenderTrigger. Fine. |
| evidence/should-render-state-triggers-test-page.png | **M3.** Empty content area, and no "RenderTriggers" heading. |
| evidence/child-component-parameterless.png | Fine. |
| evidence/child-component-with-all-parameters.png | Fine. |
| evidence/child-component-with-cascade.png | Fine. |
| evidence/child-component-with-collection.png | Fine. |
| evidence/child-component-with-complex.png | Fine. |
| evidence/child-component-with-complex-constrained.png | Fine. Reason and caller are truncated by the card width. This is existing layout. |
| evidence/child-component-with-event-callback.png | Fine. |
| evidence/child-component-with-primitives.png | Fine. |
| evidence/should-render-test-page.png | **M3.** Empty content area, and no "ShouldRender Test Page" heading. |
| evidence/home.png | Test app home, static, version heading. Fine. |
| evidence/static-weather-forecasts-page.png | Static Weather with a five-row table. Fine. |
