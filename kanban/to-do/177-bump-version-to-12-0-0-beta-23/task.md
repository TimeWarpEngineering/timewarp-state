# Bump version to 12.0.0-beta.23

## Description

`v12.0.0-beta.22` is already tagged and published, so `dev release` refuses.
Master has moved on since then (task 176, PR #708: `SchemaVersion` on the
DevTools ingest envelopes and the inspector retirement plan). Bump the package
version so the next release can be cut.

## Requirements

- `<Version>` in `source/Directory.Build.props` is `12.0.0-beta.23`. That file
  is the only place the version lives (task 165).
- Release notes for 12.0.0-beta.23 in `documentation/release-notes/`: follow
  `release12.0.0-beta.22.md` and its `toc.yml` entry. If task 176 already added
  them, check them and fill any gap. Summarize what merged since
  `v12.0.0-beta.22` (`git log v12.0.0-beta.22..origin/master`).
- No other product change.
- Cutting the release (`dev release`) is not part of this task. The launcher
  does that from master after this merges and CI is green.

## Checklist

- [ ] Bump `<Version>` to `12.0.0-beta.23`
- [ ] Release notes and `toc.yml` for 12.0.0-beta.23
- [ ] `./bin/dev build` passes
- [ ] `./bin/dev check-version` passes

## Session

- Created: 646e1578-7333-4db1-9c6f-86bcdd7290bf (2026-12-11)

## Notes

Make no hand commits on the bump branch after the bump commit: an unattested
branch tip fails the release job's attestation gate (tw-release).
