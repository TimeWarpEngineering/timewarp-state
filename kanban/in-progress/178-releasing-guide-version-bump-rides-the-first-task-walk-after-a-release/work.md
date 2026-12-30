## Session

- Implementer, task 178, 2026-12-31. Checked the release guide against the package version and local tags.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T17:18:28Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0cff0fe9-06b3-4afa-91bb-fe1a4e403dad, max-turns 80, artifacts verdict.json — 2026-12-30T17:19:57Z

## Goal (implementer restatement)

Releasing guide: version bump rides the first task walk after a release

- The guide's normal flow step 1 says the first product walk after a release carries the `-beta.N` increment (current `12.0.0-beta.23`). Do not file or walk a bump-only task.
- A stable version, a major/minor move, or a prerelease that is not `-beta.N` is still a deliberate bump: set `<Version>` on a task that says so.
- A kanban-only walk does not bump. Until a product walk merges, `dev release` refuses the already-tagged version.
- Keep the attestation rule: the walk's audit `--fix` commit is the bump and is attested with the rest of that PR. No hand commits on that branch after it.
- Other lines that say "type a version exactly once, in the props-bump PR" or "bump the version" as a remedy say the next product walk bumps it.
- Point at timewarp-ganda task 827 and `released-version.md`.
- Rewrite the guide's bump step (first product walk after a release carries it)
- Keep the attested-bump / no-hand-commits rule
- Reword the version-typed-once line and bump remedies

## Spec corrections

- "current `12.0.0-beta.23`" is now historical. Use it as an example because `source/Directory.Build.props` already specifies `12.0.0-beta.27` and the latest local beta tag is `v12.0.0-beta.26`.

## Results

The release guide now explains how the first product walk after a release increments the beta version and includes the change in the attested PR. It distinguishes deliberate version changes and kanban-only walks, and separates the next beta from recovery of a partial publish.

### How to validate

- Smoke — Read step 1 and the “Tag already exists” row in `documentation/dev-ops/releasing.md`.
- Expect — A tagged beta advances on the first product walk without a separate task or hand commit. A kanban-only walk leaves it tagged. Recovery of a partial publish uses the existing tag.
- Guide text checks passed for the new instructions, references and removal of the old bump-only advice.
- `./bin/dev build` passed with zero warnings and zero errors.
- No targeted tests apply. No production code or test files changed.
- `ganda repo audit --fix` passed with 45 checks passed, 0 failed and 7 warnings.

### Review

- Round 1, effort 1, roster `general`. Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- The `.editorconfig` (`[_Imports.razor]`) and `BannedSymbols.txt` (`Process` entries) changes match the baseline that `ganda repo audit --fix` applies. They are not part of the guide rewrite.
- Files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
