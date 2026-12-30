# Releasing guide: version bump rides the first task walk after a release

## Description

`documentation/dev-ops/releasing.md` still describes the version bump as its own pull request (step 1, "Bump the
version and merge to master", or the props-bump line in the overview). timewarp-ganda
task 827 moved that bump into the first `ganda task work` walk after a release: the walk's
`ganda repo audit --fix` on its `task/*` branch sees that origin's `<Version>` is already
a local `-beta.N` tag and writes the next prerelease. There is no bump-only path.
The cross-repo `tw-release` skill step 1 already says this (timewarp-flow task 248).

Rule: timewarp-ganda `documentation/developer/standards/released-version.md`.

## Requirements

- The guide's normal flow step 1 says the first product walk after a release carries the
  `-beta.N` increment (current `12.0.0-beta.23`). Do not file or walk a bump-only task.
- A stable version, a major/minor move, or a prerelease that is not `-beta.N` is still a
  deliberate bump: set `<Version>` on a task that says so.
- A kanban-only walk does not bump. Until a product walk merges, `dev release` refuses
  the already-tagged version.
- Keep the attestation rule: the walk's audit `--fix` commit is the bump and is attested
  with the rest of that PR. No hand commits on that branch after it.
- Other lines that say "type a version exactly once, in the props-bump PR" or "bump the
  version" as a remedy say the next product walk bumps it.
- Point at timewarp-ganda task 827 and `released-version.md`.

## Checklist

- [ ] Rewrite the guide's bump step (first product walk after a release carries it)
- [ ] Keep the attested-bump / no-hand-commits rule
- [ ] Reword the version-typed-once line and bump remedies

## Notes

Filed from timewarp-flow task 248 (2026-12-19). timewarp-architecture's guide already
names the `released-version` fix; use it as a model.

## Session

- Created: 1552818 (2026-12-19)
