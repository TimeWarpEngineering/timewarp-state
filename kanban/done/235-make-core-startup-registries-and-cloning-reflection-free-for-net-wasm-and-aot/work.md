## Goal (implementer restatement)

Make core startup, registries, and cloning reflection-free for NetWasm and AOT
Removing these reflection/startup blockers makes `TimeWarp.State` core cleanly consumable from `net11.0-netwasm` and NativeAOT while keeping 100% backwards compatibility for Blazor and `TimeWarp.Architecture`.
- Keep all existing public APIs (`AddTimeWarpState(...)`, `AddActionCatalog(...)`, `StateCloneRegistry`, `StateRegistrationRegistry`) backwards-compatible with zero breaking changes for Blazor and `TimeWarp.Architecture`.
- Replace `ImmutableInterlocked.Update` in `StateCloneRegistry` and `StateRegistrationRegistry` with a portable lock-guarded immutable swap (preserving lock-free reads and thread safety across all runtimes, including `net11.0-netwasm`).
- Emit closed DI activation factories (`static sp => new ...`) for `Store`, `Subscriptions`, and generated `State<T>` registrations in `state-clone-planner.emit.cs` (resolving each state's public constructor parameters from `IServiceProvider` without reflection activation).
- Ensure `Store`, `StateTransactionBehavior`, and `StateInitializationPreProcessor` work without open-generic reflection (`typeof(ILogger<>)` / `typeof(NullLogger<>)`) when no `ILogger<T>` is registered (for example, falling back to `NullLogger<T>.Instance` in closed factories or nullable constructor resolution while preserving user-registered loggers).
- Provide a reflection-free generated registration entry point (e.g., generated extension method on `IServiceCollection` or explicit generated registrar delegate) that registers states and clone delegates directly without `Assembly.GetCallingAssembly()` or `RuntimeHelpers.RunModuleConstructor(...)`. Keep module-initializer registration working for existing callers.
- Provide a reflection-free overload/generated entry point for `AddActionCatalog` that registers generated catalog entries directly without `Assembly.GetCustomAttribute<ActionCatalogProviderAttribute>()`.
- Keep `source/timewarp-state` free of any NetWasm or `NwUi` package references.
- Update `samples/netwasm/probe.csproj` and `samples/netwasm/bridge.cs` to reference `source/timewarp-state/timewarp-state.csproj` via `<ProjectReference>` instead of `<Compile Include="$(Core)/**/*.cs" />`, removing the local `ImmutableInterlocked` shim and verifying `samples/netwasm/run.sh` in headless Chromium. (Replacing `Engine` in `bridge.cs` with `AddGeneratedMediator<ClientPipeline>()` happens in task 236 once `timewarp-mediator` task 090 is released.)
- Verify existing unit tests, Blazor tests, and trimmed/AOT sample checks (`./bin/dev build`, `./bin/dev test`) remain green.
- Replace `ImmutableInterlocked.Update` in `StateCloneRegistry` and `StateRegistrationRegistry` with a portable thread-safe immutable swap
- Switch `Store`, `Subscriptions`, and generated `State<T>` registrations to closed activation factories (no reflection constructor lookup or open-generic logger requirement)
- Emit/expose a reflection-free state registration entry point avoiding `Assembly.GetCallingAssembly()` and `RuntimeHelpers.RunModuleConstructor(...)`
- Emit/expose a reflection-free `AddActionCatalog` entry point avoiding `Assembly.GetCustomAttribute<ActionCatalogProviderAttribute>()`
- Add unit tests covering the reflection-free registration, catalog, and cloning paths (including multi-assembly and custom-constructor states)
- Switch `samples/netwasm/probe.csproj` to `<ProjectReference>` on `timewarp-state.csproj`, drop the `ImmutableInterlocked` shim in `bridge.cs`, and verify `state`, `baseline`, and `diagnostics` modes in headless Chromium
- Run `./bin/dev build` and `./bin/dev test` and confirm zero regressions

## Session

- 2026-12-31 Implementing task 235 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T11:22:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 005cc7fd-e7b9-4729-8221-ced540edc0a6, max-turns 120, artifacts verdict.json — 2026-12-31T11:24:43Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T11:26:50Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The generated namespace follows the catalog's assembly naming convention. The explicit registrar calls both clone and service registration. The legacy assembly path keeps its module initializer and open logger fallback for existing host services. Generated factories probe overloads through IServiceProviderIsService so a persistence constructor with missing dependencies does not displace the default constructor.

The implementer brief reserves the full dev test run for CI. The final checklist item awaits that run. The edited tests use Fixie without a JARIBU_MULTI guard. The dev test endpoint has no files parameter, so the targeted checks below used Fixie on the existing Release build.

## Results

Applications can pass generated state registrars and action catalog entries directly to avoid assembly discovery and reflection activation. Registry writers now publish immutable snapshots under a lock. Closed factories create the store, subscriptions and states, and the pipeline can run without registered loggers. The NetWasm probe references the core project directly and uses its factories. The remaining mediator activation dependency belongs to task 236.

### How to validate

- Smoke with `./bin/dev build`. Release passed with zero warnings and errors.
- `tests/client-integration-tests/features/action-catalog/action-catalog-tests.cs` passed all 13 cases via `dotnet fixie tests/client-integration-tests -c Release -n -t 'ActionCatalog_*'`, including injection, cloning and two assembly registrars.
- `tests/timewarp-state-source-generator-tests/action-catalog-source-generator-tests.cs` passed in `dotnet fixie tests/timewarp-state-source-generator-tests -c Release -n` with 205 passing generator tests including the four updated golden snapshots.
- `tests/timewarp-state-tests/extensions/state-registration-tests.cs` passed all 3 legacy checks via `dotnet fixie tests/timewarp-state-tests -c Release -n -t 'StateRegistrationTests*'`.
- `dotnet publish samples/05-persistence/wasm/sample-05-wasm/sample-05-wasm.csproj -c Release -o artifacts/publish/sample-05-wasm-trimmed -p:VerifySamplesTrim=true -p:TrimmerSingleWarn=false` passed without trim warnings.
- Smoke with `PORT=18188 bash samples/netwasm/run.sh <mode>` for state, baseline and diagnostics. In headless Chromium click Increment, Save async and Reject save, waiting for each dispatch.
- Expect both counts at 1, three whole-state reads and two property reads per panel, and Rollback verified. All three modes matched. Diagnostics reported registration, catalog and manifest OK and the expected mediator activation PlatformNotSupportedException. No NW1019 warning.
- `ganda repo audit --fix` passed 45 checks with 0 failures and 7 warnings.

### Round 1 fixes

- M1. The cloning and action catalog topics now show how to pass each assembly's generated registrar and catalog directly. The cloning topic explains constructor selection and when the host uses the assemblies option.
- M2. Corrected the four Purpose and Design comments to describe the options, direct constructor calls and assembly attribute lookup.
- `./bin/dev build` passed with zero warnings and errors. This pass changed only documentation and comments. Neither finding named a test file, so no targeted tests applied.
- Smoke by comparing the examples with the generated public types and the two service collection extensions. Expect each registrar to accept the service collection and each catalog to expose its entries through `All`. Both matched.
- `ganda repo audit --fix` passed 45 checks with 0 failures and 7 warnings.

### Review disposition

- Two rounds ran at the general axis: effort 2 for round 1 and effort 1 for round 2.
- Disposition: clean. M1 (suggestion) and M2 (nit) are fixed. No finding is open or wontfix, and round 2 raised none.
- The review trail is under `review/`: `review-framework.md`, `round-1/merged.md` and `round-2/merged.md`.
- The full `./bin/dev test` run is still left to CI.
