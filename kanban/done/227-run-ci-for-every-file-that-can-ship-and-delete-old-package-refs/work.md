## Session

- Implementation: Codex, 2026-12-27
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:51:36Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:54:24Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 574e9551-d883-4e7c-9644-3d2421a0309a, max-turns 80, artifacts verdict.json — 2026-12-27T11:56:50Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:01:56Z

## Goal (implementer restatement)

- Run CI for every file that can ship, and delete old package refs
- **RR-delivery-08:** Use one rule for which paths can ship.
- **RR-delivery-12:** Delete the package refs that `dev ci` leaves on the remote.
- Add `.editorconfig`, `BannedSymbols.txt`, `.config/**` and `.tools/**` to the push filter, and test the filter against the release guard's list. Do not switch to `paths-ignore`.
- Name the manual workflow run in the release error message.
- Delete old `dev ci` package refs by age, across the whole namespace.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- Round 1 M1. Document when `dev ci` prunes package refs on origin and how expiry affects older pull requests.

The push list lacked all four inputs. ReleaseGuard.FindShippingPath stops at any path outside kanban/, including docs. The regression test checks representative build inputs and the configured package assets against that guard while retaining the explicit push allowlist. The gate already falls back to a full build for missing refs. The publisher created a parentless commit per tree and had no cleanup. I chose 30 days based on package commit time. Cleanup failures warn and retry on the next successful publication.

## Results

Master CI now runs for changes to .editorconfig, BannedSymbols.txt, .config/** and .tools/**. The release error gives the manual CI/CD Pipeline command in merge mode. After publishing packages and the note, dev ci removes package refs older than 30 days across origin, preserving the current tree and using explicit Git leases to protect concurrent updates.

### Review disposition

- Two rounds, effort 1, reviewer roster: general.
- Final counts: 0 open, 1 fixed (M1, suggestion), 0 wontfix.
- Disposition: clean. M1 asked for the package ref cleanup to be documented; the command's Design section and step 6 of `documentation/dev-ops/local-ci.md` now cover it.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- `./bin/dev build` passed with zero warnings and errors after moving comments to Design.
- Smoke with `dotnet tool run fixie -- timewarp-state-tests -c Release -n -t 'DevCli.Commands.Ci*Tests.Should_.*'`. Both files are Fixie suites without standalone JARIBU_MULTI guards. The dev test command has no files parameter.
- `ci-note-input-tests.cs` passed 7 tests. Expect the push filter to cover release inputs and skip kanban.
- `ci-fast-path-tree-tests.cs` passed 9 tests. Expect two old refs removed from the disposable origin and the current, fresh, unrelated and notes refs retained.
- Smoke with a disposable Git origin also passed with and without inherited Git worktree variables. No live cleanup or release was run.
- `ganda repo audit --fix` passed with 45 checks, 0 failures and 4 warnings (build code style, another live task, OIDC scope and written paths).
- Verify reported drift in task.md and work.md. `ganda kanban reconcile --task-id 227` landed both files. The fix-pass audit passed 45 checks with 0 failures and 4 warnings. No tests changed or were named in the finding.
- Round 1 M1 smoke check passed. Compared step 6 in the local CI guide and the command's Design section with `PrunePackageRefsAsync`, `scripts/prune-ci-packages.ps1` and the fast-path gate. Expect cleanup only after note publication, a 30-day window for review and reruns, protection for the current tree, exit 0 on cleanup warnings and full CI for a missing package ref.
- M1 `./bin/dev build` passed with 0 warnings and 0 errors after CLI self-install. No tests changed or were named in M1. Only documentation and comments changed.
- M1 `ganda repo audit --fix` passed with 45 checks, 0 failures and 4 warnings. No files were rewritten.
