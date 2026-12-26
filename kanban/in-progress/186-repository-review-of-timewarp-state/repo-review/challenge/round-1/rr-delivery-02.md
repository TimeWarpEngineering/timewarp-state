# RR-delivery-02 by grok-4.7 (reviewer-grok)

RR-delivery-02 Revise
Corrected claim: Violation. Portable symbol packages are produced for the packable libraries and are not published. `source/Directory.Build.props:23-29` sets `IncludeSymbols`, `SymbolPackageFormat` `snupkg`, `DebugType` `portable`, `PublishRepositoryUrl`, and `EmbedUntrackedSources`. `source/timewarp-state-devtools-app/timewarp-state-devtools-app.csproj:10-11` sets `IncludeSymbols` false and `IncludeBuildOutput` false, so that tools package is outside the claim. The workflow uploads `artifacts/packages/*.nupkg` (`.github/workflows/workflow.yml:166`). `ci-command.cs:14-15` and `:99` keep only paths that end in `.nupkg`. `nuget-push-service.cs:35-53` pushes only `{id}.{version}.nupkg`. The symbol server returns no package for TimeWarp.State 11.0.5, 12.0.0-beta.14, or 12.0.0-beta.26, or for TimeWarp.State.Plus 12.0.0-beta.25. Newtonsoft.Json 13.0.3 returns its snupkg. Source Link lives in the PDB that never ships, so a consumer cannot step into the library. Fix: set `DebugType` to `embedded` and delete `IncludeSymbols` and `SymbolPackageFormat`. The nupkg content test should require embedded symbols in each library dll.


Status: complete
