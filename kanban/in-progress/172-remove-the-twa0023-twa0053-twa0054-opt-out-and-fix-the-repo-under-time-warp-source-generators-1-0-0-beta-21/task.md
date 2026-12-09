# Remove the TWA0023, TWA0053, TWA0054 opt-out and fix the repo under TimeWarp.SourceGenerators 1.0.0-beta.21

## Goal (implementer restatement)

Task 171 took TimeWarp.SourceGenerators 1.0.0-beta.21 and silenced TWA0023, TWA0053, and TWA0054 so the bump could merge. This task removes those three `severity = none` lines and makes the repo build clean with the rules at their package default. Warnings are errors here, so a reported diagnostic fails the build.

TWA0023: an identifier whose type already names the role ends with that type name. Interfaces drop a leading I. Two of the same type keep the type name at the end and add a prefix. A public name in a shipped package that changes is listed in Results. A name a wire contract or an external interface fixes stays only with the rule's reasoned opt-out, and that name is listed too.

TWA0053: a comment, including an XML doc comment, lives in a Purpose, Design, or Open Questions region. Why and constraints move into Design. A comment that only restates the next line is removed. A ReSharper suppression stays on the line it affects, through the rule's allowed-prefix list, because moving it would turn the suppression off.

TWA0054: a task number or a since, until, before, from, or as-of date inside those regions is removed from the text. History stays in git. The Open Questions form `(YYYY-MM-DD, author)` stays, because the rule does not match it.

CS1591 is already off for every project in `.editorconfig`. That matches timewarp-architecture and timewarp-terminal, so XML docs are not required and TWA0053 does not have to keep a doc comment on every public member. `GenerateDocumentationFile` stays as it is. Results records this choice.

Done when the three opt-out lines are gone, the build reports none of these three diagnostics, Results records the CS1591 choice and any shipped public renames, and the suppression baseline is not above the tree.

## Description

Task 171 takes `TimeWarp.SourceGenerators` 1.0.0-beta.21 and switches TWA0023, TWA0053 and
TWA0054 off in `.editorconfig` so the repo can merge and release. This task removes those three
lines and fixes what the rules then report.

| Rule | What it reports |
|------|-----------------|
| TWA0023 | identifiers that do not end with their type stem |
| TWA0053 | comments outside a Purpose, Design, or Open Questions region |
| TWA0054 | dated text in regions |

One known conflict to settle here, seen in timewarp-mediator: a shipped project that keeps
CS1591 on needs an XML doc comment on every public member, and TWA0053 reports those comments.
timewarp-architecture and timewarp-terminal silence CS1591 on every project, so XML docs are
not required there. Follow that unless this repo has a reason to keep them, and say which way
it went in `## Results`.

The same cleanup in timewarp-nuru is task 610.

## Depends on

- 171

## Checklist

- [x] The three `dotnet_diagnostic.TWA00xx.severity = none` lines that name this task are gone from `.editorconfig`
- [x] The build is clean under TWA0023, TWA0053 and TWA0054 at their default severity
- [x] The CS1591 choice for shipped projects is made and recorded in `## Results`
- [x] No public API name changes in a shipped package, or each one is listed in `## Results`
- [ ] `ganda repo audit` passes

## Session

- Created: 0419ac41-8a5e-4219-b5dc-413ae12783ef (2026-12-07), filed from the jenzi session for Steven
- Implementer: removed the three opt-outs, renamed identifiers to the type stem, and moved comments into Design regions.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a68-e614-7f32-84c5-e7020134271b, max-turns 500, Done — 2026-12-09T12:35:44Z
- Evidence: captured the gate-named screenshots from the running test app, samples 00, 05, and 06, and DevTools (2026-12-09)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25acd-7784-7791-bcae-b9f229a9b58a, max-turns 500, Done — 2026-12-09T12:48:09Z

## Results

The TWA0023, TWA0053, and TWA0054 `severity = none` lines are gone. The solution builds with zero warnings under those rules at their package default, and warnings are errors. CS1591 stays silenced on every project, the same choice as timewarp-architecture and timewarp-terminal, so XML documentation comments were removed and `GenerateDocumentationFile` stays. Shipped public names that changed are listed below. Public `EventId` fields gained an `EventId` suffix; the name string passed to `new EventId` is the previous identifier, including the two pre-existing mismatches `JsonRequestHandled` (`"JsonRequestReceived"`) and `TimeWarpStateComponent_ShouldRender` (`"TimeWarpStateComponent_Disposing"`). Analyzer and source-generator helper types were renamed the same way and are not a caller contract. Dev CLI and script renames are not shipped. The host audit step runs `ganda repo audit`. Evidence files use the names the walk gate derives from each `@page` route, or from the razor file name when the page uses a `Route` attribute.

Shipped public renames (named arguments and properties):

- TimeWarp.State: `ActionCatalogEntry.Visibility` to `VisibilityActionVisibility` (constructor argument `visibility` to `actionVisibility`; the counter golden snapshot follows that name). `CatalogActionAttribute.Visibility` to `VisibilityActionVisibility`. `TimeWarpStateOptions.Validate` parameter `options` to `timeWarpStateOptions`. `Subscription.TimeWarpStateComponentReference` to `TimeWarpStateComponentReferenceWeakReference`.
- TimeWarp.State.Blazor: `TimeWarpStateComponent.RenderReason` to `RenderReasonRenderReasonCategory`. Protected `HandleUnregisteredParameter` parameter `parameter` to `parameterValue`. Protected `RegisterRenderTrigger` parameter `propertySelector` to `expression`. `ActionReferenceComparer.Instance` to `InstanceActionReferenceComparer`.
- TimeWarp.State.Plus: `PersistentStatePostProcessor` constructor arguments `sessionStorageService` and `localStorageService` (the local argument was `localSessionStorageService`). `TimerState` constructor argument `multiTimerOptionsAccessor` to `options`.
- TimeWarp.State.Policies: `ShouldBeSuccessful` extension parameters `result` to `testResult` and `results` to `resultsPolicyResults`.
- TimeWarp.State.DevTools.Export: `AddTimeWarpStateDevToolsExporter` `builder` to `tracerProviderBuilder`. `AddTimeWarpStateDevToolsManifest` `services` to `serviceCollection`. `MapTimeWarpStateDevToolsClientConfig` `app` to `webApplication`.
- TimeWarp.State.DevTools.Wasm: `DevToolsWasmExporter` `handler` to `httpMessageHandler`. `AddTimeWarpStateDevToolsWasmExporterAsync` `builder` to `webAssemblyHostBuilder`. `AddTimeWarpStateDevToolsWasmExporter` `services` to `serviceCollection`. `DiscoverEndpointAsync` and `ResolveEndpointAsync` `handler` to `httpMessageHandler`.
- TimeWarp.State.DevTools.Hosting: `AddTimeWarpStateDevTools` and `AddTimeWarpStateDevToolsProject` `builder` to `distributedApplicationBuilder`. `WithTimeWarpStateDevTools` `builder` to `resourceBuilder` and `devtools` to `devtoolsResourceBuilder`.
- TimeWarp.State.DevTools: `InspectorView.Selected` to `SelectedActionLogEntry`. `InspectorView.SelectedDiff` to `SelectedDiffActionDiff`. `ActionDiff` parameter `Entry` to `actionLogEntry`. `StateTree.Document.Root` to `RootNode` and the constructor parameter `root` to `node`. `StateTree.Scalar.Kind` to `KindValueKind`. `StateDiff.Node.Kind` to `KindChangeKind`.

CamelCase JSON for those renamed properties follows the new names. Sample 05 `DisplayPreferencesState.Accent` is now `AccentAccentKind` with constructor parameter `accentAccentKind`; that sample is not a shipped package. A stored payload that used the key `accent` no longer binds that member.

Page screenshots, one per touched route: [evidence/home.png](evidence/home.png), [evidence/counter-page.png](evidence/counter-page.png), [evidence/should-render-test.png](evidence/should-render-test.png), [evidence/render-triggers-test.png](evidence/render-triggers-test.png), [evidence/javascript-interop.png](evidence/javascript-interop.png), [evidence/throw-exception.png](evidence/throw-exception.png), [evidence/reset-store.png](evidence/reset-store.png), [evidence/change-route.png](evidence/change-route.png), [evidence/go-back.png](evidence/go-back.png), [evidence/event-stream.png](evidence/event-stream.png), [evidence/persistence-test.png](evidence/persistence-test.png), [evidence/server-side-persistence.png](evidence/server-side-persistence.png), [evidence/static-weather-forecasts.png](evidence/static-weather-forecasts.png), [evidence/wasm-weather-forecasts.png](evidence/wasm-weather-forecasts.png), [evidence/cacheable-weather-forecasts.png](evidence/cacheable-weather-forecasts.png), [evidence/active-actions.png](evidence/active-actions.png), [evidence/clone-test.png](evidence/clone-test.png), [evidence/iclonable-test.png](evidence/iclonable-test.png), [evidence/custom-input.png](evidence/custom-input.png), [evidence/sample-05-home.png](evidence/sample-05-home.png), [evidence/sample-06-home.png](evidence/sample-06-home.png), [evidence/sample-00-weather.png](evidence/sample-00-weather.png), [evidence/inspector.png](evidence/inspector.png). Sample 00 `/weather` stays on "Loading..." in the browser because `blazor.web.js` returns 404 (`MapStaticAssets` warning at startup). The page shell renders.

Gate-named shots from the running apps: [evidence/weather.png](evidence/weather.png), [evidence/page.png](evidence/page.png), [evidence/count-only-card.png](evidence/count-only-card.png), [evidence/every-change-card.png](evidence/every-change-card.png), [evidence/guarded-child.png](evidence/guarded-child.png), [evidence/open-child.png](evidence/open-child.png), [evidence/reference-filter-child.png](evidence/reference-filter-child.png), [evidence/text-filter-child.png](evidence/text-filter-child.png), [evidence/diff-panel.png](evidence/diff-panel.png), [evidence/folded-state-node.png](evidence/folded-state-node.png), [evidence/state-diff-view.png](evidence/state-diff-view.png), [evidence/state-tree-view.png](evidence/state-tree-view.png), [evidence/timewarp-page-render-notifier.png](evidence/timewarp-page-render-notifier.png), [evidence/clonable-page.png](evidence/clonable-page.png), [evidence/purple-counter.png](evidence/purple-counter.png), [evidence/active-actions-page.png](evidence/active-actions-page.png), [evidence/cachable-weather-forecasts-page.png](evidence/cachable-weather-forecasts-page.png), [evidence/change-route-page.png](evidence/change-route-page.png), [evidence/clone-test-page.png](evidence/clone-test-page.png), [evidence/event-stream-page.png](evidence/event-stream-page.png), [evidence/go-back-page.png](evidence/go-back-page.png), [evidence/java-script-interop-page.png](evidence/java-script-interop-page.png), [evidence/persistence-test-page.png](evidence/persistence-test-page.png), [evidence/reset-store-page.png](evidence/reset-store-page.png), [evidence/server-side-persistence-test-page.png](evidence/server-side-persistence-test-page.png), [evidence/throw-exception-page.png](evidence/throw-exception-page.png), [evidence/wasm-weather-forecasts-page.png](evidence/wasm-weather-forecasts-page.png), [evidence/child-component-with-counter-state-render-trigger.png](evidence/child-component-with-counter-state-render-trigger.png), [evidence/child-component-with-counter-state-subscription.png](evidence/child-component-with-counter-state-subscription.png), [evidence/should-render-state-triggers-test-page.png](evidence/should-render-state-triggers-test-page.png), [evidence/child-component-parameterless.png](evidence/child-component-parameterless.png), [evidence/child-component-with-all-parameters.png](evidence/child-component-with-all-parameters.png), [evidence/child-component-with-cascade.png](evidence/child-component-with-cascade.png), [evidence/child-component-with-collection.png](evidence/child-component-with-collection.png), [evidence/child-component-with-complex.png](evidence/child-component-with-complex.png), [evidence/child-component-with-complex-constrained.png](evidence/child-component-with-complex-constrained.png), [evidence/child-component-with-event-callback.png](evidence/child-component-with-event-callback.png), [evidence/child-component-with-primitives.png](evidence/child-component-with-primitives.png), [evidence/should-render-test-page.png](evidence/should-render-test-page.png), [evidence/static-weather-forecasts-page.png](evidence/static-weather-forecasts-page.png). `PurpleCounter.razor` is not placed on a route, so [evidence/purple-counter.png](evidence/purple-counter.png) shows the Purple (Local) block on the persistence page. `TimeWarpPageRenderNotifier` renders no markup, so [evidence/timewarp-page-render-notifier.png](evidence/timewarp-page-render-notifier.png) is the test app home shell that hosts it. DevTools shots follow a posted pair of CounterState snapshots, so the state tree and the diff are visible.

### How to validate

Smoke: `./bin/dev build`, then `dotnet fixie` on each test project below. This repository's `./bin/dev test` does not take file arguments and would run the full suite. None of these projects is a standalone Jaribu runfile (`#if !JARIBU_MULTI` is absent). CI runs them through `scripts/test.cs`.

Expect: the build reports 0 warnings and 0 errors. Each Fixie project exits 0. The skip in the convention example is the existing `SkipExample` demonstration.

- `./bin/dev build` — succeeded, 0 Warning(s), 0 Error(s), 00:00:19.56
- `dotnet build tools/dev-cli/dev.cs` — exit 0
- `dotnet build` of `scripts/build.cs`, `scripts/test.cs`, `scripts/clean.cs`, `scripts/package.cs`, `scripts/e2e.cs`, `scripts/e2e-build.cs`, `scripts/e2e-sut-host.cs`, `scripts/run-test-app.cs` — exit 0
- `dotnet build samples/00-state-action-handler/auto/sample-00-auto/sample-00-auto/sample-00-auto.csproj` with the local package feed — succeeded, 0 warnings, 0 errors; a later `dotnet run` of that project listened on http://localhost:5249
- `dotnet fixie timewarp-state-analyzer-tests` — 93 passed, 7.64 seconds
- `dotnet fixie timewarp-state-source-generator-tests` — 188 passed, 6.06 seconds
- `dotnet fixie timewarp-state-tests` — 173 passed, 1 skipped, 13.28 seconds
- `dotnet fixie timewarp-state-plus-tests` — 54 passed, 1 skipped, 1.05 seconds
- `dotnet fixie timewarp-state-telemetry-tests` — 21 passed, 0.10 seconds
- `dotnet fixie timewarp-state-devtools-tests` — 124 passed, 38.28 seconds
- `dotnet fixie timewarp-state-devtools-isolation-tests` — 4 passed, 0.03 seconds
- `dotnet fixie client-integration-tests` — 67 passed, 1 skipped, 10.71 seconds
- `dotnet fixie test-app-architecture-tests` — 7 passed, 1 skipped, 0.15 seconds
- Evidence pass: product code and tests were unchanged, so the build and Fixie commands above were not re-run. `dotnet run --no-build` served the test app on http://127.0.0.1:5058, sample 05 on http://127.0.0.1:5295, sample 06 on http://127.0.0.1:5296, sample 00 on http://127.0.0.1:5249, and DevTools on http://127.0.0.1:5288. `playwright-cli` wrote the gate-named png files. Sample 00 `/weather` still shows Loading.
