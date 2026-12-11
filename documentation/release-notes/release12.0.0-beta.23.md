---
uid: TimeWarpState:Release.12.0.0-beta.23.md
title: Release 12.0.0-beta.23
---

## Release 12.0.0-beta.23

### SchemaVersion on the DevTools ingest envelopes (task 176)

TimeWarp.State.DevTools.Export adds `IngestSchema`: `CurrentVersion` (1), `Normalize`, and `IsAccepted`.
`SpanIngestDocument` and `ManifestIngestDocument` carry `SchemaVersion`, and the server exporter, the Wasm exporter,
and the manifest publisher set it to `IngestSchema.CurrentVersion`. The bodies are now
`{ "SchemaVersion": 1, "Spans": [...] }` and `{ "SchemaVersion": 1, "Manifests": [...] }`.

- A missing `SchemaVersion`, or 0, reads as version 1, so emitters built before this release keep working.
- A reader accepts the current version and, once the current version is above 1, the previous one. The inspector's
  `POST /ingest/spans` and `POST /ingest/manifest` return 400 for any other value.
- Unknown JSON fields stay ignored. `StateManifest.Version` inside a manifest entry is a separate number.

### InspectorCapture is the span wire contract (task 176)

The span tag and event names are the constants on `InspectorCapture` in TimeWarp.State.DevTools.Export. A viewer reads
them from that package instead of copying the strings. TimeWarp.State.Telemetry drops its own copies and compiles
`InspectorCapture` as an internal type, so it still takes no reference on the dev-only Export package.
TimeWarp.State.DevTools.Wasm compiles `IngestSchema` internal alongside it.

### Inspector retirement plan (task 176)

The inspector UI is moving to `TimeWarp.DevTools.State` in timewarp-dev-tools. The State emitters stay in this
repository. The TimeWarp.State.DevTools.App and TimeWarp.State.DevTools.Hosting readmes state the plan: both packages
stay supported, and keep building, packing, and shipping with each release, until `TimeWarp.DevTools.State` is
published and the timewarp-architecture template host composes it. This repository takes no reference on
`TimeWarp.DevTools.*`.

### TimeWarp pins brought current (task 176)

Build and dev CLI only; no shipped package floor moves.

- TimeWarp.Amuru and TimeWarp.Amuru.Tools `3.0.0-beta.12` → `3.0.0-beta.14`.
- TimeWarp.Nuru and TimeWarp.Nuru.DevCli `4.0.0-beta.21` → `4.0.0-beta.22`.
