## Goal (implementer restatement)

Tidy the rest of Plus.

- Steven, 2026-12-27: the timers stay. Task 219 fixes them and corrects their readme. Leave `plus/features/timers/` alone here.
- **RR-plus-06:** `AssemblyInfo.ShortHash` returns the last six characters of the commit hash.
- **RR-plus-13:** Constructed: clearing a cacheable state leaves its cache valid, unless each author remembers to invalidate it.
- **RR-plus-17:** Delete code that nothing uses.
- **RR-plus-18:** Correct documentation and comments that no longer match the code.
- `ShortHash` returns the first seven characters, so Git can look it up. A test in `timewarp-architecture` expects the last six and must change when it upgrades.
- `TimeWarpCacheableState` clears its cache key and then asks the derived state to clear its data. Derived states in `timewarp-architecture` and Copic need an edit.
- Delete the unused cache interface, the unread assembly attribute, the template tests and the duplicate package setting. Before deleting `go-back-repro-tests.cs`, keep its exact-depth and single-entry cases.
- Correct the readme texts and comments listed under RR-plus-18.
- **Keep** `download-file.js` and `theme/`. Two hosts import the first, and backlog task 110 plans to finish the second.
Task 187 edits the same `assembly-extensions.cs`. Do one after the other.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

2026-12-27. Checked the claimed tree against the task 186 Plus review after tasks 187, 218 and 219.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:29:42Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0b0646b4-720d-4b4e-87b6-d091f17d02b4, max-turns 80, artifacts verdict.json — 2026-12-27T13:31:24Z

## Review

- Round 1: Done

## Notes

- Task 218 (c0152d78) already removed the unused cache interface, unread assembly property, Plus and test-app architecture template tests, and temporary go-back repro. The navigation commit suite retains both cases in `Stay_On_The_Only_Page_And_Clamp_Exact_Depth_To_Root`. The breadcrumb and page title comments already match the implementation.
- The duplicate GeneratePackageOnBuild entry was gone. Removed the remaining SDK defaults identified at lines 5, 6 and 15 of the reviewed Policies project. Kept the absence test, download helper, theme and timers.
- On upgrade, timewarp-architecture and Copic must move cacheable state reset logic from public Initialize to protected InitializeState. The architecture hash test must expect the first seven characters. Log event numbers 1000 through 1003 are unchanged, but name filters should use ActiveActionBehavior.

## Results

Plus now shows the first seven characters of a Git hash and preserves shorter identifiers. Cacheable states invalidate the key and timestamp before derived states clear their data, so repeating a request reloads it immediately. The action tracking file, log names and documentation now match ActiveActionBehavior. The Plus and Policies readmes also use the current theme action and logo path. Removed redundant Policies packaging defaults.

### How to validate

- Smoke — Fetch weather forecasts, call Initialize on the same state and repeat the fetch within ten seconds. Read ShortHash for versions 1.0.0+0123456789abcdef, 1.0.0+abcd and 1.0.0.
- Expect — Initialization clears the forecasts, key and timestamp. The second fetch restores the forecasts. The hashes are 0123456, abcd and null respectively.
- `./bin/dev build` passed with zero warnings and errors after fixing the test input nullability and local variable name.
- `./bin/dev --capabilities` lists no files parameter on test. Neither changed Fixie test has a standalone Jaribu guard.
- `tests/timewarp-state-plus-tests/extensions/assembly-extensions-tests.cs` compiled. CI runs the hash cases.
- `tests/client-integration-tests/caching/cacheable-state-tests.cs` compiled. CI runs the reset and reload case with the updated test app state.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings reported. Output listed build-code-style, pull-request-id-token and written-paths, plus an informational entry for a live task 230 walk.

### Review disposition

- Round 1, effort 1, roster general, commit 5dede053. Zero findings: 0 bug, 0 suggestion, 0 nit.
- Disposition: clean. The restatement matches the task.
- The reviewer read the diff and this record and ran no build, test or audit. The new tests compiled here and first run in CI.
- Paths: `review/review-framework.md` and `review/round-1/`.
