# Repository review scope

- Trigger: ganda repo review (comprehensive), 2026-12-23
- Repository: TimeWarpEngineering/timewarp-state
- Source checkout: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-state/master (branch master)
- Host task: 186 (kanban/to-do/186-repository-review-of-timewarp-state)

## Snapshot identity

- Reviewed revision: 3f8af2846c40a3558e8f827874ba829f626a0b49
- Local change identity: e69de29bb2d1d6434b8b29ae775ad8c2e48c5391
- Excluded host folder: kanban/to-do/186-repository-review-of-timewarp-state
- Host checkout (not the reviewed snapshot): /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-state/task-186-repository-review-of-timewarp-state at 3c65f84e95d8518e9a169bb24f999e35e0ed4f7b

Identity and changed paths are the Flow 253 identity and per-path commands, run in the source
checkout with `<sha>` = the reviewed revision and `<host>` = the excluded host folder.

## Changed paths

- none

## Snapshot check at inventory

The source checkout is now at `3c65f84e`, two host commits after the reviewed revision. `git diff
--stat 3f8af2846 3c65f84e` lists one path, the excluded host folder's `task.md`, and `git status
--porcelain` is empty. The code under review is the seeded snapshot.

## In scope

- 1136 tracked files outside `kanban/`. All of them have an owning boundary below.
- `kanban/` (864 tracked files) is not reviewed. Kitchens are read only as intent history
  (`ganda why`).
- `artifacts/` is build output and is not reviewed.
- Packages from other repositories (TimeWarp.Mediator, TimeWarp.Nuru, timewarp-dev-tools) are
  neighbours: read their public surface only when a finding needs it.

## Boundaries

This list is the unit list for `boundary-review`, in risk order. One unit per row. "Files" counts
the tracked files the boundary owns. Tests in the last column are owned too, and are read as evidence
for the production paths first.

| # | Slug | Production paths | Files | Tests and consumers it owns |
|---|------|------------------|-------|-----------------------------|
| 1 | `core` | `source/timewarp-state/` | 51 | `tests/timewarp-state-tests/` except the folders named in rows 2, 4 and 8; `tests/client-integration-tests/{pipeline,store,subscriptions,exception-handling}/` |
| 2 | `clone` | `source/timewarp-state-source-generator/state-clone*.cs`, `emitters/clone-emitter.cs` | 22 | `tests/timewarp-state-source-generator-tests/state-clone*`, `golden/clone.verified.txt`; `tests/timewarp-state-tests/cloning/`; `tests/client-integration-tests/clone/` |
| 3 | `generator` | rest of `source/timewarp-state-source-generator/`; `source/timewarp-state-analyzer/`; `source/timewarp-state-analyzer-code-fixes/` | 45 | rest of `tests/timewarp-state-source-generator-tests/`; `tests/timewarp-state-analyzer-tests/` |
| 4 | `blazor` | `source/timewarp-state-blazor/` (C#, Razor, TypeScript, tracked JS) | 45 | `tests/timewarp-state-tests/{javascript-interop,timewarp-state-component}/` |
| 5 | `plus` | `source/timewarp-state-plus/`, `source/timewarp-state-policies/` | 61 | `tests/timewarp-state-plus-tests/`, `tests/test-app-architecture-tests/`, `tests/client-integration-tests/caching/` |
| 6 | `channel` | `source/timewarp-state-telemetry/`, `source/timewarp-state-devtools-{export,wasm,hosting,app}/` | 38 | `tests/timewarp-state-telemetry-tests/`; in `tests/timewarp-state-devtools-tests/`: exporter, wasm, hosting, client-config, ingest-schema, capture and packaged-app tests |
| 7 | `inspector` | `source/timewarp-state-devtools/` | 75 (17 are css) | rest of `tests/timewarp-state-devtools-tests/`; `tests/timewarp-state-devtools-isolation-tests/`; `tests/timewarp-state-devtools-inspected-app/` |
| 8 | `delivery` | `tools/`, `scripts/`, `msbuild/`, `.github/`, `.githooks/`, `.config/`, `.tools/`, `source/Directory.Build.props`, root files | 78 | `tests/timewarp-state-packaging-tests/`; `tests/timewarp-state-tests/{packaging,release-pipeline}/` |
| 9 | `consumers` | `samples/` (245), `tests/test-app/` (128), `documentation/`, `.ai/`, `analysis/`, `assets/`, `skills/`, `.vscode/`, `.devcontainer/` (118) | 491 | `tests/test-app-end-to-end-tests/`; rest of `tests/client-integration-tests/` |

Why these lines:

- `clone` is split from `generator` because the planner is 22 files and about 4,200 lines that share
  one concern and one output. The rest of the generator and the analyzers share the linked `facts/`.
- `policies` sits with `plus` because the Plus tests are its largest in-repo user, and it is small.
- `channel` groups the projects that write or carry the span wire contract. `inspector` reads it.
- `consumers` is a sample by design. Its documentation part is read last, for drift only.

A finding on a shared file belongs to the boundary that owns the file. A finding that needs two
boundaries goes in the raiser's file with the other boundary named, for synthesis to follow.

## Budgets

| Budget | Seeded | Set | Reason |
|--------|--------|-----|--------|
| Boundary reviews | 6 | 9 | Nine cohesive boundaries. Six would force pairs above 100 production files or leave three unreviewed. |
| Files per boundary reviewer | 40 | 80 | Every boundary but `consumers` then fits whole (the largest is 78). Average file size in `source/` is about 65 lines. |
| Challenge rounds | 2 | 2 | The cap in the reference. |
| Debate iterations each | 3 | 3 | Unchanged. |
| Launcher units per run | 24 | 24 | Expected use is 15: inventory, 9 boundaries, synthesis, 2 challenge rounds, disposition, recommendations. |

A reviewer spends its files on the production paths first, then on the tests it owns. Tests it does
not reach are recorded as `sampled` or `skipped` in `coverage.md`, not as examined.

Prefer more than one model across the boundaries, and record each reviewer's model.

Status: complete
