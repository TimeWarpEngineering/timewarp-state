# Round 2 — merged findings
**Date:** 2026-12-09
**Sources:** general (one reviewer, effort 3, round-1 fix delta `faffcd97`)

## Counts

Final status of every finding raised in the review (round 1 IDs carried forward; no new findings in round 2).

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 6 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: documentation/topics/action-catalog.md:23, documentation/topics/render-control.md:8
- Description: The shipped docs named `Visibility` and `RenderReason` after the change had renamed them.
- Source: general (round 1)
- Disposition notes: Verified in round 2. `CatalogActionAttribute.Visibility` (`catalog-action-attribute.cs:41`), `ActionCatalogEntry.Visibility` (`action-catalog-entry.cs:61`), and `TimeWarpStateComponent.RenderReason` (`timewarp-state-component.render-reasons.cs:15`) exist again, so both docs are correct as written.

### M2 — Severity: suggestion — Status: fixed
- File: catalog-action-attribute.cs, action-catalog-entry.cs, timewarp-state-component.render-reasons.cs, render-subscription-context.cs, inspector-view.cs, state-diff.cs, state-tree.cs, subscriptions.cs
- Description: Stuttering names on shipped API, and no release note.
- Source: general (round 1)
- Disposition notes: Verified in round 2. The short names are kept through a reasoned `[TypeStemIdentifier]`, the private property is `ComponentWeakReference`, the generator matches and emits `visibility` again, and `release12.0.0-beta.22.md` is added and linked from `toc.yml`.

### M3 — Severity: bug — Status: fixed
- File: evidence/should-render-test-page.png, evidence/should-render-state-triggers-test-page.png, evidence/persistence-test-page.png, evidence/readme.md
- Description: Three screenshots were taken before the page finished rendering, and the readme described content they did not show.
- Source: general (round 1)
- Disposition notes: Verified in round 2. All three shots show the interactive page, and the readme lines match them.

### M4 — Severity: suggestion — Status: fixed
- File: inspector-view.cs, tools/dev-cli/endpoints/workflow/*.cs, source generator models
- Description: Positional record parameters renamed to lowerCamel produced camelCase public properties.
- Source: general (round 1)
- Disposition notes: Verified in round 2. Every listed record exposes PascalCase properties that end with the type stem, and all call sites and tests use the new names.

### M5 — Severity: suggestion — Status: fixed
- File: Design regions across Blazor, Plus, DevTools.Export, DevTools, test-app server; analyzer tests; sample 00 Weather.razor; sample 06 tracing-component.cs
- Description: Comments moved into Design regions read as detached fragments. Commented-out code, a dead test file, and one deleted comment also needed handling.
- Source: general (round 1)
- Disposition notes: Verified in round 2. The regions read as sentences that name their member. The commented-out code is gone, the dead file is deleted, the Weather.razor comment is restored, and the tracing prose reads `RenderReason`.

### M6 — Severity: suggestion — Status: fixed
- File: samples/05-persistence/.../display-preferences-state.cs
- Description: The rename changed the local-storage key, so saved preferences would reset.
- Source: general (round 1)
- Disposition notes: Verified in round 2. `Accent` and the `accent` constructor parameter are kept, so the stored key is `accent` again.

### M7 — Severity: suggestion — Status: fixed
- File: task.md `## Results`
- Description: Results did not list the public parameter renames in DevTools.
- Source: general (round 1)
- Disposition notes: Verified in round 2. Results states that the DevTools host app is not packable and lists its renames.

### M8 — Severity: suggestion — Status: fixed
- File: task.md `### How to validate`
- Description: The record did not say how the e2e and packaging tests were covered.
- Source: general (round 1)
- Disposition notes: Verified in round 2. The record names CI as the gate for both.

### M9 — Severity: nit — Status: fixed
- File: source/timewarp-state-plus/features/routing/route-state/route-state.push-route-info.cs:55
- Description: A local variable was PascalCase.
- Source: general (round 1)
- Disposition notes: Verified in round 2. The local is now `jsObjectReference`.

## New findings (round 2)

None.

## Duplicates / conflicts

None in this round.

## Checks that came back clean

- The internal `TypeStemIdentifierAttribute` copies are the rule's reasoned opt-out, which the Goal allows. They are not a suppression, and each use carries a reason. No `#pragma`, `[SuppressMessage]`, or severity line was added. No second copy conflicts under `InternalsVisibleTo`.
- Tests changed only by renaming. Generator expectations and `golden/counter.verified.txt` match master text again.
- The recorded fix-pass gates cover the delta: build, dev CLI, and the six Fixie projects the delta touches.
- Goal restatement against the task: consistent. No misread.
- No command was run beyond read-only `git` and `grep`.

## Evidence

I opened all 25 listed screenshots and judged each as a product page.

| File | Judgment |
|------|----------|
| evidence/weather.png | Sample 00 `/weather`. The title "Weather" matches the copy. The page stays on "Loading...". This is the `blazor.web.js` 404 environment problem recorded in round 1 and in Results. Not a finding. |
| evidence/diff-panel.png | DevTools Diff tab, "IncrementCount", with Count 1→4 and Label north→south. Title, tabs, and rows are coherent. |
| evidence/folded-state-node.png | DevTools State tab, "Current state" with the CounterState tree {2}: Count 4 and Label south. Fine. |
| evidence/page.png | Sample 05, "Two stores, one pipeline". The Draft note and Display preferences cards are present, and the Slate accent is selected, which is the default. Fine. |
| evidence/timewarp-page-render-notifier.png | Test app home shell, which hosts the notifier. The notifier has no markup, as Results states. Fine. |
| evidence/custom-input.png | Custom Input Test, WebAssembly, Amount 10. Title and copy match. |
| evidence/clonable-page.png | IClonable Test Page, static prerender. Count 3 and a Guid are shown, and the copy matches. |
| evidence/counter-page.png | Counter Page, WebAssembly, both counters at 3. The "incremented by 5" copy is existing product text. |
| evidence/purple-counter.png | Persistence page, interactive. The Purple (Local) block shows a Guid and count 1. Fine. |
| evidence/active-actions-page.png | Active Actions Page. The flags are all False and both launch buttons are present. Fine. |
| evidence/cachable-weather-forecasts-page.png | Cacheable Weather before the fetch: CacheKey and TimeStamp are empty and the duration is 10 seconds. This matches the "Load the Page" asserts. |
| evidence/change-route-page.png | Change Route Page. Fine. |
| evidence/clone-test-page.png | Deep Clone Test Page, "Not run". Fine. |
| evidence/event-stream-page.png | Event Stream Page, Count 3. Fine. |
| evidence/go-back-page.png | Go Back Page with the Route Stack buttons. Fine. |
| evidence/java-script-interop-page.png | JavaScript Interop Test, Count 3. Fine. |
| evidence/persistence-test-page.png | **M3 re-capture.** Persistence, WebAssembly, interactive. The Purple Guid and count 1, the Blue Guid and count 2, and both increment buttons are shown. This matches the readme. |
| evidence/reset-store-page.png | Reset Store Page. Fine. |
| evidence/server-side-persistence-test-page.png | Server Side Persistence. The heading and render mode match. Values are blank at capture, which is unchanged from round 1, and the readme claims only the heading. Not a finding. |
| evidence/throw-exception-page.png | Exception Page, with a CounterState Guid and both throw buttons. Fine. |
| evidence/wasm-weather-forecasts-page.png | Wasm Weather, interactive, "Loading...". This is the environment issue recorded in round 1 (the HttpClient base address differs from the evidence host). Not a finding. |
| evidence/should-render-state-triggers-test-page.png | **M3 re-capture.** RenderTriggers, WebAssembly, interactive. Both CounterState child cards are shown, and the registered-trigger card lists its two `RegisterRenderTrigger` lines. Each card shows the `Render Reason` row, which reads the restored property. |
| evidence/should-render-test-page.png | **M3 re-capture.** ShouldRender Test Page, interactive Server, with the button grid and the child cards. Most cards show `Render Reason: None`. The constrained-complex card shows `Paramet…` (ParameterChanged, truncated by the existing card width), which its own assert text expects. |
| evidence/home.png | Test app home, static, with the version heading and links. Fine. |
| evidence/static-weather-forecasts-page.png | Static Weather with a five-row forecast table. Title, table, and asserts are coherent. |
