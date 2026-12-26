# Architecture

Observed and intended dependencies for snapshot `3f8af2846`. This file is frozen with the inventory
checkpoint. A proposed diagram, if the findings justify one, goes in `proposed-architecture.md`.

Project names are shortened: `state` is `source/timewarp-state/timewarp-state.csproj`, and the others follow the
same pattern.

## Observed

Solid arrows are references that reach the consumer. Dotted arrows are build-time only: an analyzer, a build
order, packed content, or source compiled into a second project.

```mermaid
flowchart TD
  subgraph shipped[Packages]
    State[TimeWarp.State]
    Blazor[TimeWarp.State.Blazor]
    Plus[TimeWarp.State.Plus]
    Policies[TimeWarp.State.Policies]
    Telemetry[TimeWarp.State.Telemetry]
    Export[DevTools.Export]
    Wasm[DevTools.Wasm]
    Hosting[DevTools.Hosting]
    App[DevTools.App]
  end
  subgraph embedded[Packed inside TimeWarp.State]
    Analyzer[analyzer]
    CodeFixes[analyzer-code-fixes]
    Generator[source-generator]
  end
  Inspector[DevTools inspector, not packable]
  Mediator[[TimeWarp.Mediator]]
  MediatorGen[[TimeWarp.Mediator.Generators]]

  State --> Mediator
  Blazor --> State
  Plus --> State
  Plus --> Blazor
  Policies --> State
  Telemetry --> State
  Telemetry --> Mediator
  Export --> State
  Hosting --> App
  Inspector --> State
  Inspector --> Blazor
  Inspector --> Export
  Inspector --> Mediator
  CodeFixes --> Analyzer

  State -.packs.-> Analyzer
  State -.packs.-> CodeFixes
  State -.packs and runs.-> Generator
  Analyzer -.links facts.-> Generator
  Telemetry -.links 1 file.-> Export
  Wasm -.links 4 files.-> Export
  App -.packs publish output.-> Inspector
  Inspector -.-> MediatorGen
```

### Edges

| From | To | Kind | Source |
|------|----|------|--------|
| state | TimeWarp.Mediator | package | `source/timewarp-state/timewarp-state.csproj:44` |
| state | analyzer | build order, packed | `:49`, packed at `:74` |
| state | analyzer-code-fixes | build order, packed | `:52`, packed at `:77` |
| state | source-generator | analyzer, packed | `:55`, packed at `:75` |
| state | internals to Blazor | InternalsVisibleTo | `:66` |
| state | internals to tests | InternalsVisibleTo | `:63-65` (line 63 names no existing assembly) |
| blazor | state | project | `source/timewarp-state-blazor/timewarp-state-blazor.csproj:36` |
| blazor | analyzer, source-generator | analyzer | `:37-38` |
| blazor | TimeWarp.Mediator | package, private | `:32` |
| blazor | Microsoft.AspNetCore.Components.Web | package, in public signatures | `:27` |
| blazor | internals to `timewarp-state-tests` | InternalsVisibleTo | `:42` |
| plus | state, blazor | project | `source/timewarp-state-plus/timewarp-state-plus.csproj:32-33` |
| plus | source-generator, analyzer | analyzer | `:34-35` |
| plus | TimeWarp.Mediator | package, private | `:28` |
| plus | Components.Web, Blazored.SessionStorage, Blazored.LocalStorage | package | `:22,25,26` |
| plus | internals to `TimeWarp.State.Plus.Tests` | InternalsVisibleTo | `:39` |
| policies | state | project | `source/timewarp-state-policies/timewarp-state-policies.csproj:26` |
| policies | NetArchTest.eNhancedEdition, Shouldly | package, NetArchTest in public signatures | `:21-22` |
| telemetry | state | project | `source/timewarp-state-telemetry/timewarp-state-telemetry.csproj:18` |
| telemetry | source-generator | analyzer | `:19` |
| telemetry | TimeWarp.Mediator | package | `:14` |
| telemetry | export (`inspector-capture.cs`) | linked source, internal copy | `:24` |
| telemetry | internals to `TimeWarp.State.Telemetry.Tests` | InternalsVisibleTo | `:28` |
| export | state | project | `source/timewarp-state-devtools-export/timewarp-state-devtools-export.csproj:19` |
| export | Microsoft.AspNetCore.App, OpenTelemetry | framework and package, in public signatures | `:13-14` |
| export | internals to `TimeWarp.State.DevTools.Tests` | InternalsVisibleTo | `:23` |
| wasm | export (4 files) | linked source, internal copies | `source/timewarp-state-devtools-wasm/timewarp-state-devtools-wasm.csproj:23-26` |
| wasm | Components.WebAssembly | package, in public signatures | `:19` |
| hosting | app | project, becomes a package dependency | `source/timewarp-state-devtools-hosting/timewarp-state-devtools-hosting.csproj:28` |
| hosting | Aspire.Hosting, Aspire.Hosting.Dotnet | package, in public signatures | `:13-14` |
| hosting | internals to `TimeWarp.State.DevTools.Tests` | InternalsVisibleTo | `:19` |
| app | inspector | build and publish only | `source/timewarp-state-devtools-app/timewarp-state-devtools-app.csproj:23-27` |
| inspector | state, blazor, export | project | `source/timewarp-state-devtools/timewarp-state-devtools.csproj:19-21` |
| inspector | analyzer, source-generator | analyzer | `:22-23` |
| inspector | TimeWarp.Mediator, TimeWarp.Mediator.Generators | package | `:15,13` |
| analyzer-code-fixes | analyzer | project | `source/timewarp-state-analyzer-code-fixes/timewarp-state-analyzer-code-fixes.csproj:20` |
| analyzer | source-generator (5 `facts/` files) | linked source | `source/timewarp-state-analyzer/timewarp-state-analyzer.csproj:21-25` |
| source-generator | internals to its tests | InternalsVisibleTo | `source/timewarp-state-source-generator/timewarp-state-source-generator.csproj:18` |

Every project also gets TimeWarp.SourceGenerators and TimeWarp.Build.Tasks as private build tools
(`Directory.Build.props:47,63`).

### Consumers and tooling

| From | To | Source |
|------|----|--------|
| test app client | state, blazor, plus, analyzer, generator | `tests/test-app/test-app-client/test-app-client.csproj:26-30` |
| test app server | test app client | `tests/test-app/test-app-server/test-app-server.csproj:18` |
| inspected app | state, analyzer, generator, export | `tests/timewarp-state-devtools-inspected-app/timewarp-state-devtools-inspected-app.csproj:17-20` |
| samples 00 to 07 and 09 | source projects by path | each sample's csproj, for example `samples/07-console/sample-07-console/sample-07-console.csproj:17-19` |
| sample 00 auto | packed TimeWarp.State and TimeWarp.State.Blazor | `sample-00-auto-client.csproj:13-14` |
| sample 04 | telemetry, export, wasm, hosting | `sample-04-server.csproj:13,16`, `sample-04-wasm.csproj:20,23`, `sample-04-apphost.csproj:25` |
| `timewarp-state-tests` | four `tools/dev-cli` files and four TimeWarp.Nuru.DevCli files, linked | `tests/timewarp-state-tests/timewarp-state-tests.csproj:18-21,26-29` |
| `scripts/*.cs` | `tools/dev-cli/endpoints/nuget-package-isolation.cs`, linked | `scripts/Directory.Build.props:15` |
| `scripts/*.cs` runfiles | TimeWarp.Amuru, Amuru.Tools, Nuru | `#:package` lines 2-4 of each runfile |
| `tools/dev-cli/dev.cs` | TimeWarp.Nuru, Nuru.DevCli, Amuru, Amuru.Tools, Terminal | `tools/dev-cli/Directory.Build.props:26-30` |

`dev test` and `dev e2e` call `scripts/test.cs` and `scripts/e2e.cs`, while scripts compile a dev CLI file. The two
folders therefore depend on each other. No project reference forms that loop.

## Structure checks from facts

- **Cycles among references:** none. The order is analyzers, state, blazor, then plus. Policies, telemetry and export sit
  on state. The inspector sits on state, blazor and export. App then Hosting close the chain.
- **Transitive leaks:** none found by a search of public signatures for third-party types, not by a full API dump.
  - Blazor and Plus mark TimeWarp.Mediator private, yet implement its public interfaces. Consumers still get it through
    TimeWarp.State, whose published nuspec lists TimeWarp.Mediator.
  - `IServiceCollection` and `ILogger<>` appear in core's public API with no package reference. On .NET 11 they are part
    of `Microsoft.NETCore.App.Ref` 11.0.1, so every consumer has them.
- **Duplicate types by linking:** the ingest types exist as public types in Export and as internal copies in Wasm.
  `InspectorCapture` exists three times. The Design region of `inspector-capture.cs:15-18` says this is deliberate.

## Intended

Rules come from enforced checks and from Design regions or comments beside the code. "Existing" means a machine check
fails today when the rule is broken. "Partial" says what gets past it.

| # | Rule | Intent source | Check |
|---|------|---------------|-------|
| C1 | TimeWarp.State must not reference Blazor or JavaScript interop | `source/timewarp-state/assembly-marker.cs:7`; `no-blazor-dependency-tests.cs:15-23` | Existing, for references the compiler records. See the `core` lead on unused references. The allow-list also rejects a non-private package |
| C2 | A packed package declares only allow-listed dependency ids | `tools/dev-cli/endpoints/nuspec-dependency-allow-list.cs:17-65` | Existing: `dev pack` on each nuspec, and `nuspec-dependency-allow-list-tests.cs:26` on non-private package references |
| C3 | TimeWarp.State must not reference TimeWarp.Mediator.Generators | `source/timewarp-state/timewarp-state.csproj:37` | Partial: C2 catches a normal reference. A `PrivateAssets="all"` one, the usual form for a generator, gets past both checks |
| C4 | Telemetry takes no reference on Export | `timewarp-state-telemetry.csproj:23`; `state-snapshot-recorder.cs:10` | Existing at `dev pack` through C2. The `dev test` half reads package references, not project references |
| C5 | The inspector does not reference Telemetry | `source/timewarp-state-devtools/assembly-marker.cs:6-8` | Existing: `inspector-loop-tests.cs:99-101` |
| C6 | An inspected app never references the inspector, and Export holds no `IState` types | `inspected-app-isolation-tests.cs:5-11` | Existing: same file, lines 17 and 37 |
| C7 | Wasm does not reference OpenTelemetry | `source/timewarp-state-devtools-wasm/global-usings.cs:7` | Existing through C2 |
| C8 | The analyzer assembly keeps compiler-only references, so code fixes live apart | `timewarp-state-analyzer-code-fixes.csproj:3-4` | Existing: Roslyn rule RS1038 with warnings as errors |
| C9 | Roslyn is pinned to the consumer floor, 5.12.0, and is never a package dependency | `Directory.Packages.props:41-46` | Existing: `nuspec-dependency-allow-list-tests.cs:61,106` |
| C10 | One State graph builder. Analyzers share per-symbol facts and build no graph | `graph/state-graph-builder.cs:6-7` | Partial: linking shares the facts at compile time. Nothing stops a second builder |
| C11 | Pipeline order is 200, 300, 350, 400, and host behaviors start at 500 | `source/timewarp-state/assembly-marker.cs:18-22`; `source/timewarp-state-telemetry/assembly-marker.cs:8-10` | None found for the host floor of 500 |
| C12 | Plus follows the State action, handler and state policies | `tests/timewarp-state-plus-tests/architecture-tests.cs:1-8` | Existing: same file |
| C13 | The span contract has one definition. Renaming a tag bumps `IngestSchema.CurrentVersion` | `inspector-capture.cs:11-18` | Partial: linking keeps one definition. No check found that ties a rename to the version |

No dependency-direction check exists in `ganda repo audit --list-checks`. The only matches concern pins, icons, URLs and
central package management.

## Observed against intended

- **Forbidden edges:** none found. Each observed edge is consistent with C1 to C9.
- **Cycles:** none.
- **Weak checks:** C3, C10, C11 and C13. A proposed check for a rule that holds today stays here and does not become a
  candidate task on its own.

## Evidence gaps

A gap is not a violation. Each names a question, the sources checked, and where the rule would live.

| # | Question | Checked | Home for the rule |
|---|----------|---------|-------------------|
| G1 | Which of `scripts/` and `tools/dev-cli/` owns build automation? | Design regions of `dev.cs`, `e2e.cs`, `test-command.cs`. They describe today's delegation, not a direction | Design region in `tools/dev-cli/dev.cs` |
| G2 | Why does Plus ship as `timewarp-state-plus.dll` when every sibling uses its package id? | The csproj, `nupkg-content-tests.cs:148` (pins the name, gives no reason), `ganda why` (no task) | `<AssemblyName>` or a comment in the csproj |
| G3 | When do Hosting, App and the inspector leave this repository? | `inspector-capture.cs:11-12` names the new viewer. Only two readme files state an exit condition | Design region in `add-timewarp-state-dev-tools.cs` |

## Documentation drift seen so far

Read last, and only the architecture prose in `claude.md`, `ai-context.md`, `readme.md` and `documentation/overview.md`. The
`consumers` boundary owns these. They are recorded here as input and get finding IDs there.

- `claude.md` "Package Structure" lists three published packages. Nine are packable.
- `claude.md` "Core Libraries" omits Telemetry and all five DevTools projects.
- `claude.md` and `documentation/overview.md:44` name TimeWarp.Mediator 15.0.0-beta.10. The pin is 15.0.0-beta.13
  (`Directory.Packages.props:13`).
- `ai-context.md:5-15` matches the observed diagram.

Status: complete
