# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/176-add-schema-version-to-dev-tools-ingest-and-plan` vs `master`, product commit `55a3ae7b`, checked against the original task and `## Goal (implementer restatement)`.

## Summary

The change adds `IngestSchema.CurrentVersion` (1) and a PascalCase `SchemaVersion` on both ingest envelopes. The server exporter, the Wasm exporter, and the manifest publisher set that constant. Both endpoints return 400 when `IngestSchema.IsAccepted` refuses the value, and a missing property still deserializes to 0, which the rule reads as version 1. `InspectorCapture` is now the only code definition of the listed tag strings; Telemetry compiles that same file as an internal type, and the App and Hosting readmes state the retirement plan. The restatement matches the task. The recorded `## Results` and `### How to validate` cover the build, the Fixie ingest and telemetry suites, and pack. No product defect stood out on the diff.

## Goal check

The restatement does not drop or rewrite a requirement. It names the same constant, the same JSON name, the same acceptance rule, the same three writers, the same tag list, and the same retirement conditions (task 007 and architecture task 595, no `TimeWarp.DevTools.*` reference, no deletion in this task). Compiling `inspector-capture.cs` into Telemetry under `INSPECTOR_CAPTURE_INTERNAL` is how the restatement meets "one definition" without a production reference on the dev-only Export package. The task allows the Wasm build to keep the type internal and forbids a second set of constants for the viewer. This is the same source file, not a second set. The acceptance line "ingest test runfiles" is the repo's Fixie projects driven by `scripts/test.cs` (itself a runfile). Results say that plainly and name the commands that went green.

`StateRenderKinds.Prerender` and `Interactive` in `TimeWarp.State` still spell `prerender` and `interactive`. The task limits the string fold to the export, telemetry, and devtools projects, and Results say the core type stays because it cannot reference Export. That matches the task.

## Recorded results

`## Results` names the build (0 warnings, 0 errors), `dotnet fixie timewarp-state-devtools-tests` (145 passed), the `*Ingest*` filter (50 passed, including the 21 new tests), `dotnet fixie timewarp-state-telemetry-tests` (21 passed), and `./bin/dev pack` including App, Hosting, Export, Wasm, and Telemetry. `### How to validate` gives smoke commands and concrete expect lines for status codes, the serialized envelopes, the tag grep, and the two retirement sections. Gates were not re-run.

## Issues

No issues.
