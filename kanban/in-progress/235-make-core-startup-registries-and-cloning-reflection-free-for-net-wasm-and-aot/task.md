# Make core startup, registries, and cloning reflection-free for NetWasm and AOT

## Description

Tasks 188 and 234 proved `TimeWarp.State` core runs on `net11.0-netwasm` with `NwUi.Browser 0.24.0` and `NetWasm.Sdk 0.18.1` without needing `net10.0` multi-targeting. However, `samples/netwasm/probe.csproj` still compiles `source/timewarp-state/**/*.cs` directly with local shims in `bridge.cs` because four runtime/startup paths in `TimeWarp.State` fail under NetWasm's reflection-free AOT environment:

1. `ImmutableInterlocked.Update` is absent from NetWasm's immutable collection surface (`source/timewarp-state/features/cloning/state-clone-registry.cs` and `source/timewarp-state/extensions/state-registration-registry.cs`).
2. `AddTimeWarpState` calls `Assembly.GetCallingAssembly()` when no assemblies are configured (`source/timewarp-state/extensions/service-collection-extensions.add-timewarp-state.cs`) and `StateRegistrationRegistry.Apply` calls `RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle)` (`state-registration-registry.cs`), throwing `PlatformNotSupportedException` / `ArgumentException` under NetWasm.
3. `AddActionCatalog` calls `assembly.GetCustomAttribute<ActionCatalogProviderAttribute>()` (`source/timewarp-state/extensions/service-collection-extensions.add-action-catalog.cs`), throwing `PlatformNotSupportedException` and emitting `NW1019` under NetWasm.
4. `AddTimeWarpState` and the clone generator (`source/timewarp-state-source-generator/state-clone-planner.emit.cs`) register `Store`, `Subscriptions`, `ILogger<>`, and concrete `State<T>` types via reflection-based `TryAddScoped<T>()` / `TryAddTransient<T>()` / open generic `TryAddSingleton(typeof(ILogger<>), typeof(NullLogger<>))` instead of closed activation factories.

Removing these reflection/startup blockers makes `TimeWarp.State` core cleanly consumable from `net11.0-netwasm` and NativeAOT while keeping 100% backwards compatibility for Blazor and `TimeWarp.Architecture`.

## Requirements

- Keep all existing public APIs (`AddTimeWarpState(...)`, `AddActionCatalog(...)`, `StateCloneRegistry`, `StateRegistrationRegistry`) backwards-compatible with zero breaking changes for Blazor and `TimeWarp.Architecture`.
- Replace `ImmutableInterlocked.Update` in `StateCloneRegistry` and `StateRegistrationRegistry` with a portable lock-guarded immutable swap (preserving lock-free reads and thread safety across all runtimes, including `net11.0-netwasm`).
- Emit closed DI activation factories (`static sp => new ...`) for `Store`, `Subscriptions`, and generated `State<T>` registrations in `state-clone-planner.emit.cs` (resolving each state's public constructor parameters from `IServiceProvider` without reflection activation).
- Ensure `Store`, `StateTransactionBehavior`, and `StateInitializationPreProcessor` work without open-generic reflection (`typeof(ILogger<>)` / `typeof(NullLogger<>)`) when no `ILogger<T>` is registered (for example, falling back to `NullLogger<T>.Instance` in closed factories or nullable constructor resolution while preserving user-registered loggers).
- Provide a reflection-free generated registration entry point (e.g., generated extension method on `IServiceCollection` or explicit generated registrar delegate) that registers states and clone delegates directly without `Assembly.GetCallingAssembly()` or `RuntimeHelpers.RunModuleConstructor(...)`. Keep module-initializer registration working for existing callers.
- Provide a reflection-free overload/generated entry point for `AddActionCatalog` that registers generated catalog entries directly without `Assembly.GetCustomAttribute<ActionCatalogProviderAttribute>()`.
- Keep `source/timewarp-state` free of any NetWasm or `NwUi` package references.
- Update `samples/netwasm/probe.csproj` and `samples/netwasm/bridge.cs` to reference `source/timewarp-state/timewarp-state.csproj` via `<ProjectReference>` instead of `<Compile Include="$(Core)/**/*.cs" />`, removing the local `ImmutableInterlocked` shim and verifying `samples/netwasm/run.sh` in headless Chromium. (Replacing `Engine` in `bridge.cs` with `AddGeneratedMediator<ClientPipeline>()` happens in task 236 once `timewarp-mediator` task 090 is released.)
- Verify existing unit tests, Blazor tests, and trimmed/AOT sample checks (`./bin/dev build`, `./bin/dev test`) remain green.

## Checklist

- [x] Replace `ImmutableInterlocked.Update` in `StateCloneRegistry` and `StateRegistrationRegistry` with a portable thread-safe immutable swap
- [x] Switch `Store`, `Subscriptions`, and generated `State<T>` registrations to closed activation factories (no reflection constructor lookup or open-generic logger requirement)
- [x] Emit/expose a reflection-free state registration entry point avoiding `Assembly.GetCallingAssembly()` and `RuntimeHelpers.RunModuleConstructor(...)`
- [x] Emit/expose a reflection-free `AddActionCatalog` entry point avoiding `Assembly.GetCustomAttribute<ActionCatalogProviderAttribute>()`
- [x] Add unit tests covering the reflection-free registration, catalog, and cloning paths (including multi-assembly and custom-constructor states)
- [x] Switch `samples/netwasm/probe.csproj` to `<ProjectReference>` on `timewarp-state.csproj`, drop the `ImmutableInterlocked` shim in `bridge.cs`, and verify `state`, `baseline`, and `diagnostics` modes in headless Chromium
- [ ] Run `./bin/dev build` and `./bin/dev test` and confirm zero regressions

## Session

- Created: 2313179 (2026-12-31)

## Notes

- Follow-up to tasks 188 (report: `kanban/done/188-.../report/analysis.md`) and 234 (PR #763).
- `net11.0-netwasm` consumes `net11.0` libraries directly via NuGet roll-forward, so no `net10.0` target framework is required.
- Companion card in `timewarp-mediator`: task 090 (closed DI activation factories in `AddGeneratedMediator`).
