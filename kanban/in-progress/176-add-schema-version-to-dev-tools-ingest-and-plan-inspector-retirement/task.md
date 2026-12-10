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

- [x] Both ingest documents emit `SchemaVersion`, and the current inspector accepts a missing value, 0, and 1, and rejects a value other than those.
- [x] An extra JSON field on either document does not fail the request.
- [x] Exporters set the property from `IngestSchema.CurrentVersion`.
- [x] The tag strings above have one definition, on `InspectorCapture`, and the other projects in this list use the constants.
- [x] The App and Hosting readmes state the retirement plan, and both projects still build and pack.
- [x] `./bin/dev build` and the ingest test runfiles are green.

## Goal (implementer restatement)

Give the two DevTools ingest envelopes (`SpanIngestDocument` for `POST /ingest/spans`, `ManifestIngestDocument` for `POST /ingest/manifest`) one shared integer `SchemaVersion`, so the viewer moving to timewarp-dev-tools can tell which shape an emitter sent. Make `InspectorCapture` the one definition of the span tag and event names, and write down when the packaged inspector (App and Hosting) retires.

Acceptance, in my words:

- `IngestSchema.CurrentVersion` (public const, value 1) lives in `TimeWarp.State.DevTools.Export` and is compiled into the Wasm build too.
- Both documents carry a PascalCase `SchemaVersion` property; the server exporter, the Wasm exporter, and the manifest publisher set it to `IngestSchema.CurrentVersion`.
- Both endpoints accept a missing `SchemaVersion`, 0, and 1 (current; the previous integer once current is above 1) and answer 400 for any other value. Unknown JSON fields stay ignored.
- `InspectorCapture` says in its Design region that its constant list is the wire contract. No other copy of those strings is left in the export, telemetry, or devtools projects (Telemetry's `StateSnapshotRecorder` copies and `TimeWarpStateTelemetry.ActivitySourceName` literal go; Telemetry compiles the shared file as an internal type, the way Wasm does, so a production package takes no dependency on the dev-only Export package).
- The App and Hosting readmes state the retirement plan; both still build and pack. Projects are not deleted and no deletion task is filed.
- `./bin/dev build` and the ingest tests are green.

## Checklist

- [x] Add `IngestSchema.CurrentVersion` and `SchemaVersion` on both documents
- [x] Writers set the constant; the inspector enforces the accepted values
- [x] Tests for missing, 0, 1, a rejected value, and an unknown field
- [x] Tag literals folded onto `InspectorCapture`
- [x] Retirement plan in the App and Hosting readmes

## Session

- Created: 2389794 (2026-12-10), from timewarp-dev-tools task 005.
- 2026-12-11: implement pass (Claude Opus 5.5) — IngestSchema, SchemaVersion on both envelopes, telemetry tag constants folded onto InspectorCapture, retirement plan in readmes.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session df1b238e-c655-4ac5-b13f-d23b1437d687, max-turns 500, Done — 2026-12-10T22:31:35Z
- Reviewer: Grok session 01a26215-6377-7500-875b-9ba24c075c99 (2026-12-11). Round 1, effort 2, roster general.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26215-6377-7500-875b-9ba24c075c99, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T22:37:34Z

## Results

The two DevTools ingest envelopes now carry one integer `SchemaVersion`. `IngestSchema` in `TimeWarp.State.DevTools.Export` holds `CurrentVersion` (1) and the acceptance rule `IsAccepted`: a missing value or 0 reads as 1, the current version is accepted, the previous integer is accepted once the current version is above 1, and anything else is refused. `SpanIngestDocument` and `ManifestIngestDocument` gain a PascalCase `SchemaVersion` beside `Spans` and `Manifests`. The server span exporter, the Wasm exporter, and the manifest publisher set it from `IngestSchema.CurrentVersion`; the Wasm project compiles `ingest-schema.cs` as an internal type like the other shared files. `POST /ingest/spans` and `POST /ingest/manifest` answer 400 for a refused version and still ignore unknown fields. `InspectorCapture`'s Design region now names its constant list as the span wire contract. TimeWarp.State.Telemetry dropped its own copies of the tag strings (`StateSnapshotRecorder` constants and the `"TimeWarp.State"` literal on `TimeWarpStateTelemetry.ActivitySourceName`) and compiles `inspector-capture.cs` as an internal type under `INSPECTOR_CAPTURE_INTERNAL`, so the production package takes no reference on the dev-only Export package. The Export readme gained a Wire contract section.

Retirement plan (written into the App and Hosting readmes): `TimeWarp.State.DevTools.App` and `TimeWarp.State.DevTools.Hosting` stay supported until `TimeWarp.DevTools.State` is published from timewarp-dev-tools (task 007) and the timewarp-architecture template host (task 595) composes that plugin. This repository takes no package or project reference on `TimeWarp.DevTools.*`. Deleting the two packages is a later task, filed after both successors are in use; this task does not file it and does not remove the projects.

Note: the `prerender` and `interactive` values also appear as `IStateRenderKind.Prerender` / `Interactive` in the core `TimeWarp.State` project, which is outside the export/telemetry/devtools scope and cannot reference Export; left as is.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors).
- Tests are Fixie test projects, not standalone Jaribu runfiles (no `#if !JARIBU_MULTI` guard); run per project the way `scripts/test.cs` does:
  - `dotnet fixie timewarp-state-devtools-tests` (covers `tests/timewarp-state-devtools-tests/ingest-schema-tests.cs` new, `span-exporter-tests.cs` edited, and the existing ingest, wasm exporter, and inspector tests) — 145 passed.
  - `dotnet fixie timewarp-state-devtools-tests -n --tests "*Ingest*"` — 50 passed, including all 21 new tests and `DevToolsSpanExporter_Should.PostOnlyCapturedSpans`.
  - `dotnet fixie timewarp-state-telemetry-tests` (covers the telemetry tag-constant change) — 21 passed.
- `./bin/dev pack` — all packages packed, including `TimeWarp.State.DevTools.App`, `TimeWarp.State.DevTools.Hosting`, `TimeWarp.State.DevTools.Export`, `TimeWarp.State.DevTools.Wasm`, and `TimeWarp.State.Telemetry`.
- No package reference changed, so `deps check` does not apply.

### How to validate

Smoke:

- `./bin/dev build`
- `dotnet tool restore && dotnet fixie timewarp-state-devtools-tests --tests "*Ingest*"`
- `dotnet fixie timewarp-state-telemetry-tests`

Expect:

- `IngestSchema_Should`, `SpanIngestSchemaVersion_Should`, `ManifestIngestSchemaVersion_Should`, and `IngestWriters_Should` pass: both routes return 200 for a missing `SchemaVersion`, 0, and 1, return 400 for 2, -1, and a non-numeric value, and return 200 with an unknown field in the envelope and in an item.
- The server exporter, Wasm exporter, and manifest publisher bodies deserialize with `SchemaVersion == IngestSchema.CurrentVersion`, and the serialized envelope reads `{"SchemaVersion":1,"Spans":[]}` / `{"SchemaVersion":1,"Manifests":[]}`.
- `grep -rn '"timewarp\.state\.' source/timewarp-state-telemetry source/timewarp-state-devtools*` finds only `inspector-capture.cs`.
- `source/timewarp-state-devtools-app/readme.md` and `source/timewarp-state-devtools-hosting/readme.md` have a `## Retirement plan` section.

### Review

Round 1, effort 2, roster general. Disposition: **clean**. No open findings. No misread between `## Goal (implementer restatement)` and the original task. No wontfix and no escalation.

Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Origin: timewarp-dev-tools task 005. Both advisors (Claude Opus 5.5 and Claude Fable 5.1, 2026-11-27) asked for an integer schema version on the two ingest routes, acceptance of the current version and the previous one, unknown fields ignored, and the span tag names as public constants in `TimeWarp.State.DevTools.Export`.
- The constants already exist on `InspectorCapture`. This task makes that list the contract. It does not rename the tags.
- timewarp-dev-tools task 007 consumes the published Export package and applies the same acceptance rule. It can start against a package that has no `SchemaVersion` yet, treating a missing property as version 1.
