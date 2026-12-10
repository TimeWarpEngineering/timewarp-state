# TimeWarp.State.DevTools.App

Published TimeWarp DevTools inspector, packed the way Aspire packs its dashboard.

The package is framework-dependent and has no runtime identifier. `tools/TimeWarp.State.DevTools.dll` is the app. `TimeWarp.State.DevTools.Hosting` depends on this package and starts that dll with the AppHost's .NET host (`DOTNET_HOST_PATH`, the running `dotnet` muxer, `DOTNET_ROOT/dotnet`, then `dotnet`). Reference Hosting from the AppHost; do not reference this package from the inspected app.

`build/TimeWarp.State.DevTools.App.targets` and `buildTransitive/TimeWarp.State.DevTools.App.targets` set `TimeWarpStateDevToolsAppPath` to `tools/TimeWarp.State.DevTools.dll` and, on an Aspire AppHost, stamp that path as assembly metadata `timewarpstatedevtoolspath`.

The inspector project in this repository stays unpackable. This package is the publish output, produced in the same release as Hosting and at the same version.

## Retirement plan

The inspector UI is moving to `TimeWarp.DevTools.State` in timewarp-dev-tools (that repository's task 007). The State emitters stay here, and both sides share the JSON posted to `POST /ingest/spans` and `POST /ingest/manifest`. That JSON carries `SchemaVersion` from `IngestSchema.CurrentVersion`, and the span tag names are the constants on `InspectorCapture`, both in `TimeWarp.State.DevTools.Export`.

- `TimeWarp.State.DevTools.App` and `TimeWarp.State.DevTools.Hosting` stay supported until `TimeWarp.DevTools.State` is published from timewarp-dev-tools and the timewarp-architecture template host (task 595) composes that plugin.
- This repository does not take a package reference or a project reference on `TimeWarp.DevTools.*`.
- Deleting these two packages is a later task, filed after both successors are in use. Until then they keep building, packing, and shipping with each release.
