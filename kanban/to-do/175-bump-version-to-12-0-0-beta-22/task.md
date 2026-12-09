# Bump version to 12.0.0-beta.22

## Description

`v12.0.0-beta.21` is already tagged and published, so `dev release` refuses.
Master has moved on since then (tasks 172, 173, 174). Bump the package version
so the next release can be cut.

## Requirements

- `<Version>` in `source/Directory.Build.props` is `12.0.0-beta.22`. That file
  is the only place the version lives (task 165).
- Add release notes for 12.0.0-beta.22 if `documentation/release-notes/` has a
  file per beta; follow the newest existing beta file and its `toc.yml` entry.
  Summarize what merged since `v12.0.0-beta.21` (`git log v12.0.0-beta.21..origin/master`).
- No other product change.
- Cutting the release (`dev release`) is not part of this task. The launcher
  does that from master after this merges and CI is green.

## Checklist

- [ ] Bump `<Version>` to `12.0.0-beta.22`
- [ ] Release notes and `toc.yml`, if the repo keeps them per beta
- [ ] `./bin/dev build` passes

## Session

- Created: 93ad4548-013a-4c64-9c90-20b504388d44 (2026-12-09)

## Notes

Make no hand commits on the bump branch after the bump commit: an unattested
branch tip fails the release job's attestation gate (tw-release).
