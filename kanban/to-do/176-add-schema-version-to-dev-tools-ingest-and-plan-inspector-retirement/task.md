# Add schemaVersion to DevTools ingest and plan inspector retirement

## Description

timewarp-dev-tools task 005 accepted the emitter/viewer split. The State emitters stay in this repository. The State inspector UI moves to `TimeWarp.DevTools.State` in timewarp-dev-tools (task 007). The two repositories then share the JSON posted to `POST /ingest/spans` and `POST /ingest/manifest`.

Those envelopes have no schema number today. `SpanIngestDocument` and `ManifestIngestDocument` in `TimeWarp.State.DevTools.Export` serialize with the property names they declare (`Spans`, `Manifests`, PascalCase). A reader that meets an older or newer emitter cannot tell which shape it was given.

This task adds one integer schema version to both envelopes, keeps the span tag strings on the public constants that already exist, and writes the retirement plan for the packaged inspector. It does not delete `TimeWarp.State.DevTools.App` or `TimeWarp.State.DevTools.Hosting`.

## Requirements

### Schema version

- Add one public current-version constant in `TimeWarp.State.DevTools.Export` (working name `IngestSchema.CurrentVersion`). Both envelopes use that constant. The two routes do not carry different numbers.
- Add a `SchemaVersion` property to `SpanIngestDocument` and `ManifestIngestDocument`. The JSON name is `SchemaVersion`, beside `Spans` and `Manifests`. Do not switch those documents to camelCase.
- Writers (`DevToolsSpanExporter`, the Wasm exporter, and `DevToolsManifestPublisher`) set the property to `IngestSchema.CurrentVersion`. The Wasm project compiles the same document files under `DEVTOOLS_WASM`, so the new members stay valid in that build.
- `IngestSchema.CurrentVersion` starts at 1.
- A missing `SchemaVersion`, and the default value 0, means version 1. Documents already in the field have no property, and they keep working.
- The current inspector accepts the current version. Once the constant is greater than 1 it also accepts the previous integer. Any other value is a 400, the same status the endpoint uses for JSON it will not read.
- Unknown JSON fields stay ignored. `StateManifest.Version` inside a manifest document is a different number. Do not reuse it as the envelope version.

### Tag constants

`InspectorCapture` already publishes the span tag and event names the viewer reads:

`ActivitySourceName`, `ActionTagName`, `StateTypeTagName`, `InspectorTagName`, `SnapshotJsonTagName`, `SnapshotTruncatedTagName`, `SnapshotEventName`, `DiffEventName`, `KindTagName`, `InitKind`, `StoreTagName`, `RenderTagName`, `PrerenderRender`, `InteractiveRender`, `RuntimeTagName`, `ServerRuntime`, `WasmRuntime`.

- That list is the wire contract. Say so on the type, in the Design region: callers use the constants.
- The public contract is the server package. The `DEVTOOLS_WASM` build may keep the type internal. Do not add a second set of constants for the viewer.
- Replace any remaining copy of those strings in the export, telemetry, and devtools projects with the constant.

### Retirement plan

Write the plan into the readmes of `TimeWarp.State.DevTools.App` and `TimeWarp.State.DevTools.Hosting`, and record it under `## Results` when this task finishes. The plan is:

- Both packages stay supported until `TimeWarp.DevTools.State` is published from timewarp-dev-tools (task 007) and the timewarp-architecture template host (task 595) composes that plugin.
- This repository does not take a package reference or a project reference on `TimeWarp.DevTools.*`.
- Deleting the two packages is a later task, filed after both of those successors are in use. This task does not file that deletion and does not remove the projects.

## Acceptance criteria

- [ ] Both ingest documents emit `SchemaVersion`, and the current inspector accepts a missing value, 0, and 1, and rejects a value other than those.
- [ ] An extra JSON field on either document does not fail the request.
- [ ] Exporters set the property from `IngestSchema.CurrentVersion`.
- [ ] The tag strings above have one definition, on `InspectorCapture`, and the other projects in this list use the constants.
- [ ] The App and Hosting readmes state the retirement plan, and both projects still build and pack.
- [ ] `./bin/dev build` and the ingest test runfiles are green.

## Checklist

- [ ] Add `IngestSchema.CurrentVersion` and `SchemaVersion` on both documents
- [ ] Writers set the constant; the inspector enforces the accepted values
- [ ] Tests for missing, 0, 1, a rejected value, and an unknown field
- [ ] Tag literals folded onto `InspectorCapture`
- [ ] Retirement plan in the App and Hosting readmes

## Session

- Created: 2389794 (2026-12-10), from timewarp-dev-tools task 005.

## Notes

- Origin: timewarp-dev-tools task 005. Both advisors (Claude Opus 5.5 and Claude Fable 5.1, 2026-11-27) asked for an integer schema version on the two ingest routes, acceptance of the current version and the previous one, unknown fields ignored, and the span tag names as public constants in `TimeWarp.State.DevTools.Export`.
- The constants already exist on `InspectorCapture`. This task makes that list the contract. It does not rename the tags.
- timewarp-dev-tools task 007 consumes the published Export package and applies the same acceptance rule. It can start against a package that has no `SchemaVersion` yet, treating a missing property as version 1.
