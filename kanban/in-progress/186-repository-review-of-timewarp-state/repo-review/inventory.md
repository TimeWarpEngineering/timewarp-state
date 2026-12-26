# Inventory

Snapshot `3f8af2846` of `TimeWarpEngineering/timewarp-state`, clean checkout. Paths are relative to the
source checkout. Written from manifests and source. Line counts are `wc -l`. Type and test counts are
line greps, so they are approximate: a partial type counts once per declaration.

## Build shape

- Solution: `timewarp-state.slnx`. It has 13 source, 12 test, 3 test-app and 12 sample projects.
- Not in the solution: `samples/00-state-action-handler/auto/` (2 projects, with its own `.sln`). It is
  the only consumer that restores the packed packages (`sample-00-auto-client.csproj:13-14`).
- Target `net11.0`, warnings as errors, documentation file on: `Directory.Build.props:16,30,32`. The three
  Roslyn projects target `netstandard2.0`.
- SDK `11.0.100`, `latestMinor`: `global.json:3-4`.
- One product version literal, `12.0.0-beta.26`, at `source/Directory.Build.props:9`.
  `msbuild/repository.props:30` reads it with a regex, and `TWSV001` fails the build when it is empty.
- Central package management: `Directory.Packages.props`. No lock files.
- Restores go to `artifacts/nuget-packages`: `nuget.config:7`, `Directory.Build.props:10`.
- Non-.NET manifest: `source/timewarp-state-blazor/tsconfig.json`. There is no `package.json`.
- Local tools: `.config/dotnet-tools.json` (7 tools, among them `fixie.console` and `docfx`).

## Projects and ownership

| Project | Ships as | Files | Owns |
|---------|----------|-------|------|
| `source/timewarp-state` | `TimeWarp.State` | 51 | Store, `State<T>`, subscriptions, state initialization (order 200) and transaction (order 300) behaviors, clone registry, action catalog, State manifest model, persistence abstractions, `ClientPipeline` and `ServerPipeline` markers |
| `source/timewarp-state-source-generator` | inside `TimeWarp.State` (`analyzers/dotnet/cs`) | 49 | One incremental generator: facts, one State graph, emitters for dispatch methods, `[Reducer]` handlers, catalog, persistence `Load`, clones and registration, manifest |
| `source/timewarp-state-analyzer` | inside `TimeWarp.State` | 15 | Rules TWS0001 to TWS0015. Compiles five generator `facts/` files as linked source |
| `source/timewarp-state-analyzer-code-fixes` | inside `TimeWarp.State` | 3 | Code fix for TWS0013 |
| `source/timewarp-state-blazor` | `TimeWarp.State.Blazor` | 45 | `TimeWarpStateComponent`, input component, render subscriptions (order 400), JavaScript dispatch, TypeScript and tracked JS |
| `source/timewarp-state-plus` | `TimeWarp.State.Plus` (assembly `timewarp-state-plus`) | 50 | Routing, persistence services, action tracking, timers, theme, cacheable state |
| `source/timewarp-state-policies` | `TimeWarp.State.Policies` | 11 | NetArchTest policies for actions, handlers, action sets and states |
| `source/timewarp-state-telemetry` | `TimeWarp.State.Telemetry` | 12 | Action spans and state snapshots (order 350) |
| `source/timewarp-state-devtools-export` | `TimeWarp.State.DevTools.Export` | 13 | Server span exporter, manifest publisher, ingest documents, span tag names |
| `source/timewarp-state-devtools-wasm` | `TimeWarp.State.DevTools.Wasm` | 6 | Browser span exporter. Compiles four Export files as linked source |
| `source/timewarp-state-devtools-hosting` | `TimeWarp.State.DevTools.Hosting` | 4 | Aspire resource for the inspector |
| `source/timewarp-state-devtools-app` | `TimeWarp.State.DevTools.App` | 3 | Packs the published inspector under `tools/`. No C# |
| `source/timewarp-state-devtools` | not packable | 75 | Blazor Server inspector, its own store, ingest endpoints |

Nine packages ship. `source/` holds about 25,150 lines, and 9,100 of them are the generator and analyzers.

## Public surface

- **Packages.** Public type declarations: core 55, Blazor 24, Plus 73, Policies 9, Telemetry 8, Export 15,
  Hosting 2, Wasm 3. Plus is the widest because each nested `ActionSet`, `Action` and `Handler` is public.
- **Host entry points.** `AddTimeWarpState`, `AddActionCatalog`, `LogTimeWarpStateMiddleware` (core);
  `AddTimeWarpStateBlazor`, `AddJavaScriptDispatch` (Blazor); `AddTimeWarpStatePersistence`
  (Plus); `AddTimeWarpStateTelemetry`; `AddTimeWarpStateDevToolsExporter`,
  `MapTimeWarpStateDevToolsClientConfig` (Export); `AddTimeWarpStateDevToolsWasmExporterAsync` (Wasm);
  `AddTimeWarpStateDevTools`, `AddTimeWarpStateDevToolsProject`, `WithTimeWarpStateDevTools` (Hosting).
- **Pipeline weave.** Assembly attributes, not calls: orders 200 and 300 at
  `source/timewarp-state/assembly-marker.cs:31-32`, 350 at `source/timewarp-state-telemetry/assembly-marker.cs:16`,
  400 at `source/timewarp-state-blazor/assembly-marker.cs:16`. Plus behaviors are opt-in by the host
  (`source/timewarp-state-plus/assembly-marker.cs:7-8`).
- **HTTP.** `POST /ingest/spans` (`source/timewarp-state-devtools/span-ingest-endpoint.cs:35`),
  `POST /ingest/manifest` (`source/timewarp-state-devtools/manifest-ingest-endpoint.cs:37`), and
  `GET /_timewarp/state-devtools` (`source/timewarp-state-devtools-export/timewarp-state-dev-tools-client-config.cs:43`).
- **Wire contract.** `IngestSchema.CurrentVersion` is 1 (`source/timewarp-state-devtools-export/ingest-schema.cs:27`).
  The tag names are on `InspectorCapture`. A viewer in the timewarp-dev-tools repository reads the same
  contract (`inspector-capture.cs:11-12`).
- **CLI (`dev`, repo-internal).** Local routes: `build`, `ci`, `e2e`, `pack`, `run`, `test`, `verify-samples`,
  `workflow`. Clean, self-install and check-version come from TimeWarp.Nuru.DevCli (`tools/dev-cli/dev.cs`, Design).
- **Templates.** None. `samples/` is the nearest thing a consumer copies.

## Generators, analyzers and emitted code

- One generator, `TimeWarpStateGenerator` (`source/timewarp-state-source-generator/timewarp-state-generator.cs`).
  Diagnostics TWSG001 to TWSG003, all errors.
- Emitted code can be read, without a build, in
  `tests/timewarp-state-source-generator-tests/golden/*.verified.txt` (`clone`, `counter`, `failures`,
  `persistence-bare`, `shapes`). No golden file contains the manifest or a `[Reducer]` handler. Their
  tests are `state-manifest-tests.cs` and `reducer-handler-generator-tests.cs`.
- 15 analyzer rules, TWS0001 to TWS0015: 10 errors, 4 warnings (TWS0002, TWS0007, TWS0011, TWS0013) and 1 info
  (TWS0003). Table: `source/timewarp-state-analyzer/AnalyzerReleases.Unshipped.md`.
- Second emitter, sample only: `samples/09-declared-actions/sample-09-generator/`. It plays the role of another
  generator that declares actions for State to serve (task 160).
- Analyzers applied to the whole repo: BannedApiAnalyzers with `BannedSymbols.txt`, TimeWarp.SourceGenerators
  (TW0007, TWA0004 and others), `Microsoft.CodeAnalysis.Analyzers`. Severities are in `.editorconfig`.

## Tests

Fixie runs every suite except the end-to-end one, which is MSTest with Playwright. Counts are public
`void` or `Task` methods, helpers included.

| Project | Methods | Covers |
|---------|---------|--------|
| `tests/timewarp-state-tests` | 226 | Core, Blazor component and interop, generated clones at run time, packaging rules, release pipeline |
| `tests/timewarp-state-source-generator-tests` | 157 | Generator output, incrementality, clone planner |
| `tests/timewarp-state-devtools-tests` | 155 | Inspector, exporters, hosting, packaged app |
| `tests/timewarp-state-analyzer-tests` | 117 | TWS rules and the code fix |
| `tests/timewarp-state-plus-tests` | 71 | Routing, persistence, timers, action tracking, policies on Plus |
| `tests/client-integration-tests` | 69 | Test app client through a real container |
| `tests/timewarp-state-telemetry-tests` | 30 | Spans and snapshots |
| `tests/test-app-end-to-end-tests` | 27 | Test app in a browser |
| `tests/test-app-architecture-tests` | 7 | Policies on the test app |
| `tests/timewarp-state-devtools-isolation-tests` | 4 | Inspected app stays free of the inspector |
| `tests/timewarp-state-packaging-tests` | 4 | `.nupkg` layout. Run by `dev pack`, not `dev test` |

No unit test under `tests/timewarp-state-plus-tests` covers Plus theme state. The name appears only in test app pages and
one generator test.

Recorded results, not rerun here: `kanban/done/184-…/work.md` `## Results` reports a passing build and a passing
`dev workflow --mode pr` with 778 passes and 4 skips. The same record says one packaged-consumer test had no run
after its last fix. Status of that claim: `unverified`.

## Region coverage

All 238 `.cs` files under `source/` have a Purpose region, and so do 9 Razor or script files. 240 files have a
Design region. TWA0004 is an error in `.editorconfig:311`, so Purpose is enforced.

## Leads for boundary reviewers

These are questions the inventory raised. They are not findings, they have no ID, and nobody has tested them.
A reviewer confirms or drops each one from the code.

| Boundary | Lead |
|----------|------|
| `core` | `tests/timewarp-state-tests/architecture/no-blazor-dependency-tests.cs:6-8` says an unused PackageReference still appears in `GetReferencedAssemblies`. `tests/timewarp-state-devtools-inspected-app/program.cs:6` relies on the opposite. If the second is right, the test misses an unused leftover reference. |
| `core` | `source/timewarp-state/timewarp-state.csproj:63` grants internals to `Test.App.Client.Integration.Tests`. No project has that assembly name. |
| `core` | `source/timewarp-state/timewarp-state.csproj:28` sets a property to itself, and lines 81-83 name `build`, `buildMultiTargeting` and `buildTransitive` folders that hold no tracked files. |
| `core`, `inspector` | `type-stem-identifier-attribute.cs` exists in both projects as an internal copy. |
| `clone` | `state-clone-planner.metadata.cs:108-116` hard-codes the repo's assembly names, with `timewarp-state-plus` beside `TimeWarp.State.Plus`. The DevTools assemblies are not in the list. |
| `generator` | `AnalyzerReleases.Shipped.md` is empty of rules although betas ship. The header says that is deliberate until 12.0. |
| `blazor` | Compiled `wwwroot/js` output and its source maps are tracked in git, and an MSBuild target that works around the TypeScript clean step (`timewarp-state-blazor.csproj:49-55`). |
| `plus` | No `<AssemblyName>` in `timewarp-state-plus.csproj`, so the shipped dll is `timewarp-state-plus.dll`. The layout test pins that name (`nupkg-content-tests.cs:148`). |
| `channel` | The production Telemetry package compiles its span contract from a file owned by the dev-only Export project (`timewarp-state-telemetry.csproj:24`). |
| `channel` | Hosting repeats two environment variable names owned by Export and the inspector. Tests assert that they match (`add-timewarp-state-dev-tools.cs:29-30,37-38`). |
| `inspector` | The inspector is moving to another repository (`source/timewarp-state-devtools-app/readme.md:13-15`). How much of this project should still be here? |
| `delivery` | `scripts/{build,clean,package,run-test-app}.cs` beside `dev build`, `clean`, `pack` and `run`. `dev test` and `dev e2e` do delegate to scripts. |
| `delivery` | `fixie.console` is 3.4.0 in `.config/dotnet-tools.json`, and `Fixie.TestAdapter` is 4.2.0 in `Directory.Packages.props:67`. |
| `consumers` | `samples/08-notifications/` holds only a readme. There is no sample 01. Root files such as `code-review-2026-06-11.md` and `sourcegraph-tool.md` look like leftovers. |

Status: complete
