# Coverage

One row per area. Each boundary unit replaces its own `skipped` row with what it read. Statuses:
`examined`, `sampled`, `skipped`, `unverified`.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| Source project files, `Directory.*.props`, `msbuild/`, `global.json`, `nuget.config`, solution | inventory | examined | Read in full for the inventory and the edge list |
| Test and sample project files | inventory | sampled | Reference lines read, not every property |
| `source/timewarp-state/` | `core` | examined | All 51 files read in full |
| Tests owned by `core` | `core` | sampled | Store, state, transaction, initialization, registration and subscription tests read, some in part. The rest are listed under Coverage in the boundary file |
| Clone planner and clone emitter | `clone` | examined | All 22 files read in full |
| Tests owned by `clone` | `clone` | examined | Generator clone tests, the clone golden file, runtime cloning tests and `client-integration-tests/clone/` read. Not run |
| Rest of the generator, analyzers, code fixes | `generator` | examined | All files read in full, except `is-external-init.cs` (12 lines), listed only |
| Tests owned by `generator` | `generator` | sampled | Most generator and analyzer tests read in full. Manifest, registration, reducer-shape, JSON, inheritance and read-only-property tests listed or read in part. Not run |
| `source/timewarp-state-blazor/` | `blazor` | examined | All 45 files read. Only the start of each `.js.map` file was viewed |
| Tests owned by `blazor` | `blazor` | examined | All seven interop and component test files read in full. Not run |
| `source/timewarp-state-plus/`, `source/timewarp-state-policies/` | `plus` | examined | All 61 files read (50 and 11) |
| Tests owned by `plus` | `plus` | examined | `timewarp-state-plus-tests/`, `test-app-architecture-tests/` and `client-integration-tests/caching/` read. Not run |
| Telemetry, DevTools Export, Wasm, Hosting, App | `channel` | examined | All 38 files read in full |
| Tests owned by `channel` | `channel` | sampled | Telemetry, exporter, client-config, wasm, hosting and capture tests read, some in part. Ingest-schema, manifest and packaged-app tests read in part. Not run |
| `source/timewarp-state-devtools/` | `inspector` | examined | All 75 files read in full, stylesheets included |
| Tests owned by `inspector` | `inspector` | examined | Inspector, ingest and CORS tests and both isolation projects read. Some long lines were cut. Not run |
| `tools/`, `scripts/`, `msbuild/`, `.github/`, `.githooks/`, `.config/`, `source/Directory.Build.props` | `delivery` | examined | All files read. Not run |
| Root files and `.tools/` | `delivery` | sampled | Build, package and tool settings read in full. `.gitignore`, `.aider.conf.yml`, `code-review-2026-06-11.md` and the suppression baseline read in part. `readme.md`, `ai-context.md` and `unlicense.txt` not read |
| Tests owned by `delivery` | `delivery` | examined | Packaging, package rule and release pipeline tests read, except two small support files. Not run |
| `samples/` | `consumers` | sampled | 62 files read in full, among them the main program and state files. Template pages, layouts and css not read. Sample 00 server built and run in a temporary copy |
| `tests/test-app/` | `consumers` | sampled | 33 files read: hosts, pipeline, notifications, weather and counter actions. Most pages and the clone test objects searched only |
| `documentation/`, `claude.md`, `readme.md` | `consumers` | sampled | Links, versions and cited lines checked by search. `documentation/topics/` and `ai-context.md` not read (budget) |
| `tests/test-app-end-to-end-tests/`, rest of `tests/client-integration-tests/` | `consumers` | sampled | Searched for the pages and types they use. Assertions not read (budget). Not run |
| `.ai/`, `analysis/`, `assets/`, `skills/`, `.vscode/`, `.devcontainer/` | `consumers` | skipped | Budget. Listed and searched only |
| Test projects not listed in another row | the boundary that owns them in `scope.md` | skipped | Named and counted only |
| Recorded build and test results (`kanban/done/184-…/work.md`) | inventory | unverified | Taken from the record, not rerun |
| `kanban/` | none | skipped | Out of scope. Read only as intent history |
