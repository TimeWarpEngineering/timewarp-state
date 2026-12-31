# Move NetWasm sample to net11.0-netwasm and drop net10 workarounds

## Description

Task 188 built `samples/netwasm` targeting `net10.0-netwasm`, which prevented NuGet from restoring `net11.0`-only packages. That forced three workarounds into the repository:

1. `Directory.Packages.props` pins `Microsoft.Extensions.Logging.Abstractions` to `10.0.0` (while the rest of the repo is on `11.0.1`).
2. `samples/netwasm/probe.csproj` sets `VersionOverride="10.0.0"` on `Microsoft.Extensions.DependencyInjection` in diagnostics mode.
3. `samples/netwasm/run.sh` clones `TimeWarpEngineering/timewarp-mediator` from GitHub into `bin/mediator` and compiles its `.cs` files directly because `net10.0-netwasm` cannot reference the `TimeWarp.Mediator` NuGet package.

However, `NetWasm.Sdk` matches any `*-netwasm` TFM (`NetWasm.Sdk.Tfm.props`), and NuGet TFM roll-forward lets a `net11.0-netwasm` project consume both `net10.0-netwasm` packages (`NetWasm.Ref`, `NetWasm.App.Ref`, `NwUi.Browser`) and `net11.0` libraries (`TimeWarp.Mediator`, Microsoft 11.0.1 packages).

Switch `samples/netwasm` to `net11.0-netwasm`, drop the `10.0.0` pins and the Mediator git-clone workaround, and verify the packaged `TimeWarp.Mediator` flow end-to-end in the browser.

## Requirements

- Change `<TargetFramework>` in `samples/netwasm/probe.csproj` from `net10.0-netwasm` to `net11.0-netwasm`.
- Replace the Mediator git clone in `samples/netwasm/run.sh` and `<Compile Include="bin/mediator/source/timewarp-mediator/*.cs" />` in `samples/netwasm/probe.csproj` with `<PackageReference Include="TimeWarp.Mediator" />` (using the version already pinned in `Directory.Packages.props`).
- Remove the `10.0.0` pins:
  - Update `Microsoft.Extensions.Logging.Abstractions` in `Directory.Packages.props` to `11.0.1` (aligned with the other Microsoft 11.0.1 packages).
  - Remove `VersionOverride="10.0.0"` from `Microsoft.Extensions.DependencyInjection` in `samples/netwasm/probe.csproj` (ensure `Directory.Packages.props` supplies `11.0.1`).
- Keep `source/timewarp-state` linked in `samples/netwasm/probe.csproj` as in task 188 (do not modify shipped packages or public APIs in this task).
- Evaluate upgrading `NetWasm.Sdk` (`0.17.1` -> `0.18.1`) in `samples/netwasm/global.json` and `NwUi.Browser` (`0.23.0` -> `0.24.0`) in `Directory.Packages.props`; adopt them if all three sample modes publish and pass cleanly, otherwise keep the existing pins and note why in `work.md`.
- Update `samples/netwasm/readme.md` (and `samples/overview.md` if needed) to remove references to `net10`, `VersionOverride="10.0.0"`, and cloning Mediator from GitHub.
- Keep `samples/netwasm` out of the shipped packages and out of `dev verify-samples` (existing `SampleInputs_Should_` tests stay green).

## Checklist

- [x] Switch `samples/netwasm/probe.csproj` to `net11.0-netwasm`
- [x] Replace the Mediator git-clone workaround in `samples/netwasm/run.sh` and `probe.csproj` with `<PackageReference Include="TimeWarp.Mediator" />`
- [x] Remove the `10.0.0` Microsoft package pins in `Directory.Packages.props` and `samples/netwasm/probe.csproj` (use `11.0.1`)
- [x] Test upgrading `NetWasm.Sdk` to `0.18.1` and `NwUi.Browser` to `0.24.0` (keep if clean)
- [x] Update `samples/netwasm/readme.md` (and `samples/overview.md` if applicable)
- [x] Verify `state`, `baseline`, and `diagnostics` modes all publish cleanly on `net11.0-netwasm`
- [x] Verify `state` mode in a headless browser (Increment -> Save async -> Reject save produces `1/1`, whole-state reads `3/3`, property reads `2/2`, status `Rollback verified`) and confirm `diagnostics` mode runs its startup checks
- [x] Run repo build and tests (`./bin/dev build` / `./bin/dev test`) to confirm nothing in the main build or tests regressed

## Session

- Created: 1124329 (2026-12-31)

## Notes

- Follow-up to task 188 (PR #762). Steven confirmed we want `net11.0-netwasm` and no `net10` workarounds in the repo (2026-12-31).
- Quick probe on `NetWasm.Sdk 0.17.1` confirmed `<TargetFramework>net11.0-netwasm</TargetFramework>` restores `NwUi.Browser` + a `net11.0` library and publishes a `JsModule` browser bundle cleanly.
