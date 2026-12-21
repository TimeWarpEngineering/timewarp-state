# Work log — task 180

## Goal (implementer restatement)

- Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2 (timewarp-flow blob `cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`).
- Save the procedure script pinned by git blob (`tools-timewarp-path-migration.sh`, blob `0e503cd45e4fc1e161820052f57c73676cb2a9af`) to a file outside the checkout.
- Run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the edits its Allowed updates table permits, one commit, then post-checks Q1 to Q9 on it.
- Record Q10 (host) and Q11 (after merge) by kind.
- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a `paths-ignore` filter that `ttp triggers` stops on, a failed pre-check, or a stopping match under Allowed updates, change nothing and end Blocked, naming each path.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write a `### Migration evidence` section: the plan lines, then one line per check id with its kind and its result.
- Done when on the merged default branch: `.timewarp/dev.jsonc`, `.timewarp/ganda.jsonc`, `.timewarp/suppression-baseline.json`, `.timewarp/line-cap-baseline.json`, `.timewarp/source-comments-baseline.json`, `.timewarp/region-annotations-baseline.json` are all missing.
- Recheck first: test those conditions again before changing anything.

## Review

- Round 1: Blocked — open M1
- Fix pass 2: M1 fixed — Q5 classification probes rerun from the claimed worktree root and source/; recorded under Q5
- Round 2: Done
## Notes

- Branch base `b49b4806`; origin/HEAD `54899527` adds only the task 180 kanban landing, so P3 and Q2 read origin/HEAD.
- Pre-migration commit `df16b809` (work.md only). Apply-only probe commit `f576ac34` (dangling, `git commit-tree` of the `ttp apply` index; never on the branch). Migration commit `46f018bb`.
- Procedure script saved outside the checkout at `/tmp/ttp-timewarp-state.sh` (blob `0e503cd4`); spec at `/tmp/ttp-spec-180.md` (blob `cfcfe8af`).
- Classification probes ran in scratch detached linked worktrees under `/tmp`, removed afterwards; probe commits were made there only.
- `vscode-window-icon` warning in P6/Q6 was fixed by the `ganda repo audit --fix` gate in the ignored, untracked `.vscode/settings.json`; nothing tracked changed.

## Results

This moves timewarp-state's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to the vendor-qualified `.tools/timewarp/` paths (tools-timewarp-paths revision 2). Three tracked files move with unchanged bytes and mode: `.timewarp/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, and `.timewarp/suppression-baseline.json` and `.timewarp/region-annotations-baseline.json` to `.tools/timewarp/ganda/audit/`. The repository tracks no `ganda.jsonc`, `line-cap-baseline.json` or `source-comments-baseline.json`, so those rows are `missing` and nothing is created. Two comments that named `.timewarp/dev.jsonc` (`documentation/dev-ops/local-ci.md`, the Design region of `tools/dev-cli/endpoints/workflow-command.cs`) now name the canonical path. No key, value or baseline entry changed, no workflow filter changed, no package bump.

### How to validate

Smoke:

- `git diff -M --stat origin/master...HEAD` shows three renames at 100% plus the two one-line comment edits and kanban files.
- `ls .timewarp` shows no mapped file (the directory is gone; `.gitignore` keeps `/.timewarp/signals/`).
- `ganda repo audit --verbose` from the worktree root.

Expect:

- `analyzer-suppressions` reports 158 suppressions, none above the baseline; `region-annotations` and `source-file-line-cap` pass; `source-comments` skips (off), same as before the move.
- A probe `#pragma warning disable CA1822` in a tracked `.cs` file fails `analyzer-suppressions` and names `.tools/timewarp/ganda/audit/suppression-baseline.json`.
- `dev workflow` on a pull request touching only `readme.md` or `assets/logo.png` still decides `Full build` (dev.jsonc `buildPaths` is read from the canonical path).

Gates:

- `./bin/dev build`: pass (0 warnings, 0 errors).
- Test files: none added or edited. The only code-file change is a comment in `tools/dev-cli/endpoints/workflow-command.cs` (dev CLI, no test file covers it); behavior covered by the Q4/Q7 `dev workflow` classification runs below.
- `ganda repo audit --fix`: pass (45 passed, 0 failed, 0 warnings); no tracked file changed.
- Fix pass 2 (work.md only, no code change): no build or test file rerun; `ganda repo audit --fix`: pass (45 passed, 0 failed, 0 warnings); nothing changed.

### Migration evidence

```text
Spec: tools-timewarp-paths revision 2, sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161
Plan:
plan .timewarp/dev.jsonc -> .tools/timewarp/dev-cli/dev.jsonc: legacy-only => move
plan .timewarp/ganda.jsonc -> .tools/timewarp/ganda/ganda.jsonc: missing => none
plan .timewarp/suppression-baseline.json -> .tools/timewarp/ganda/audit/suppression-baseline.json: legacy-only => move
plan .timewarp/line-cap-baseline.json -> .tools/timewarp/ganda/audit/line-cap-baseline.json: missing => none
plan .timewarp/source-comments-baseline.json -> .tools/timewarp/ganda/audit/source-comments-baseline.json: missing => none
plan .timewarp/region-annotations-baseline.json -> .tools/timewarp/ganda/audit/region-annotations-baseline.json: legacy-only => move
Apply: result: moved 3, removed 0 identical legacy copies
Checks:
- P1 ran: ganda 1.0.0-beta.40+22ec1a3cceac32d267826486346bf9ffc28bad68; merge-base --is-ancestor 23859d8d exit 0
- P2 ran: Directory.Packages.props:16 TimeWarp.Nuru.DevCli Version="4.0.0-beta.26" (tools/dev-cli uses CPM, no other pin)
- P3 ran: origin/HEAD tracks .timewarp/dev.jsonc 100644 76aa57d7, .timewarp/region-annotations-baseline.json 100644 c65a2364, .timewarp/suppression-baseline.json 100644 5af94eda; nothing under .tools
- P4 n/a: ganda.jsonc is not tracked
- P5 ran: probes from root and source/: readme.md pr build, assets/logo.png pr build ("Build path changed", proves buildPaths read), kanban/overview.md pr skip, kanban/overview.md push build, documentation/index.md pr skip; no conflict warning, no "could not be read"
- P6 ran: ganda repo audit --verbose pass (43 passed, 0 failed, 1 advisory warning vscode-window-icon); analyzer-suppressions 158 none above baseline; source-file-line-cap pass; source-comments skip (off); region-annotations pass
- P7 ran: ttp refs: documentation/dev-ops/local-ci.md:15 and tools/dev-cli/endpoints/workflow-command.cs:12 name .timewarp/dev.jsonc; nothing names .tools/
- P8 ran: ttp triggers exit 0; workflow.yml pull_request runs for every legacy path (no-filter); workflow.yml push skips every legacy path (paths filter), no => needs, no => stop
- P9 source review: local-ci.md:15 prose (replace); workflow-command.cs:12 code comment in a Design region, no read of the path (replace); no workflow filter to widen (push skipped the legacy paths); dev.jsonc entries name neither namespace; no ganda.jsonc, so no worktree.onCreate
- Q1 ran: ttp check: pass (three canonical files keep mode 100644 and blob from origin/HEAD)
- Q2 ran: git diff -M --stat origin/HEAD...HEAD: three renames at 100%, local-ci.md 1 line, workflow-command.cs 1 line, kanban task.md/work.md; no deletions
- Q3 n/a: ganda.jsonc is not tracked
- Q4 ran: the P5 probes at 46f018bb from root and source/: identical decisions (build, build, skip, push build, skip); no conflict warning
- Q5 ran: Q4 in the claimed worktree (a linked worktree) at HEAD 15f2c13c, from the root and from source/, DEV a copy of ./bin/dev outside the checkout; probe commits made off-branch with git commit-tree on HEAD (readme.md c8f2c650, assets/logo.png 5ed79657, kanban/overview.md 2c2b6aca, documentation/index.md f41a0ffa), never on the task branch: readme.md pr build ("Build path changed: readme.md"), assets/logo.png pr build ("Build path changed: assets/logo.png"), kanban/overview.md pr skip, kanban/overview.md push build, documentation/index.md pr skip, identical from root and source/ and equal to Q4; no conflict warning (`exist and differ`), no "could not be read"; branch HEAD and working tree unchanged afterwards. Q3 part n/a (no ganda.jsonc), so no scratch clone
- Q6 ran: ganda repo audit --verbose pass; analyzer-suppressions 158 none above baseline, source-file-line-cap pass, source-comments skip, region-annotations pass (equal to P6); probe #pragma warning disable CA1822 in tools/dev-cli/global-usings.cs failed analyzer-suppressions naming .tools/timewarp/ganda/audit/suppression-baseline.json; reverted, git status clean. No line-cap baseline, so no line-cap probe
- Q7 ran: ttp classify df16b809..f576ac34 (apply result only) pull_request "Build path changed: .timewarp/dev.jsonc" decision: build, push decision: build; 46f018bb..probe of each canonical file pull_request "Build path changed: .tools/timewarp/..." decision: build (dev.jsonc, suppression-baseline.json, region-annotations-baseline.json)
- Q8 ran: ttp triggers exit 0; workflow.yml pull_request runs for every canonical path; push decisions equal P8 (skips both namespaces)
- Q9 n/a: worktree.onCreate is not declared (no ganda.jsonc)
- Q10 host: see the walk's audit and the pull request checks
- Q11 after merge: Flow 273 (push filter skips both namespaces, so a push run of the merge commit starts only for the tools/ comment edit)
```

### Review disposition

Round 1 (general, effort 1) requests a fix pass for M1. One bug is open, with zero suggestions, nits, fixes or exceptions. The Q5 record repeats the detached worktree results from Q4. Record the classification results from the claimed worktree root and `source/` as well, keeping probe commits off the task branch. See `review/review-framework.md` and the host-generated `review/round-1/merged.md` and `review/round-1/verdict.json`.

Fix pass (implement-fix-2): M1 fixed. The Q4 probes ran in the claimed worktree from the root and from `source/`. Each probe commit was built with `git commit-tree` on HEAD `15f2c13c` and kept off the task branch. All five decisions match Q4 from both directories, with no conflict or read warning. The Q5 line under Migration evidence holds the probe ids and results.

Round 2 (general, effort 1) closes M1. The four probe commits each change only the recorded path. Q5 records all five decisions from both required directories, matching Q4 without warnings. Final disposition after two rounds is clean, with one fixed bug, zero open findings, zero suggestions or nits and no exceptions. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

## Checklist additions

None.

## Refactor proposal

None.

## Spec corrections

None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 492b29da-ba18-41b5-b7f6-794747c3a391, max-turns 500, Done — 2026-12-21T09:23:26Z
- Round 1 general review by Codex (effort 1, turn budget 80), with a read-only reference search by gpt-6-luna.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts verdict.json — 2026-12-21T09:24:51Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 13e05c79-f288-46c3-a150-34e976e0c94a, max-turns 500, Done — 2026-12-21T09:26:25Z
- Round 2 general review by Codex (effort 1, budget 80), with a read-only search by gpt-6-luna.
