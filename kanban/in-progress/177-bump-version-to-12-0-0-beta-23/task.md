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

## Goal (implementer restatement)

Make master releasable as 12.0.0-beta.23, since 12.0.0-beta.22 is already tagged and `dev release` refuses it.

Acceptance criteria:

- `source/Directory.Build.props` `<Version>` reads `12.0.0-beta.23`; no other file carries the version.
- `documentation/release-notes/release12.0.0-beta.23.md` exists in the beta.22 shape (uid front matter, title,
  sections per change) and summarizes `v12.0.0-beta.22..origin/master`: task 176 (`SchemaVersion` on the DevTools
  ingest envelopes, `InspectorCapture` as the wire contract, the inspector retirement plan) and the audit pin moves.
- `toc.yml` lists Release 12.0.0-beta.23 first.
- No other product change; `./bin/dev build` and `./bin/dev check-version` pass. No release is cut here.

## Checklist

- [x] Bump `<Version>` to `12.0.0-beta.23`
- [x] Release notes and `toc.yml` for 12.0.0-beta.23
- [x] `./bin/dev build` passes
- [x] `./bin/dev check-version` passes

## Session

- Created: 646e1578-7333-4db1-9c6f-86bcdd7290bf (2026-12-11)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7b31fea9-e58f-41b7-8272-00a52c5819ea, max-turns 500, Done — 2026-12-11T01:03:23Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a262a0-5b13-7371-b8b0-52831ee54768, max-turns 80, effort 1, roster general, round 1, disposition clean, artifacts general.md, merged.md, disposition.md — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a262a0-5b13-7371-b8b0-52831ee54768, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-11T01:07:20Z

## Results

Bump the TimeWarp.State package version to 12.0.0-beta.23 in `source/Directory.Build.props`, the only place it
lives, so the next release can be cut after `v12.0.0-beta.22`. Add `release12.0.0-beta.23.md` with a `toc.yml`
entry. It covers what merged since `v12.0.0-beta.22`: task 176 (`SchemaVersion` on the DevTools ingest envelopes
with `IngestSchema`, `InspectorCapture` as the span wire contract, and the inspector retirement plan) and the audit
moves of the build-only Amuru and Nuru pins. Task 176 had added no release notes. There is no other product change.

### How to validate

- Smoke: `./bin/dev check-version`
- Expect: `Version in source: 12.0.0-beta.23`, latest NuGet `12.0.0-beta.22`, `✓ Version in source is new — safe to release.`
- Smoke: open `documentation/release-notes/release12.0.0-beta.23.md` and `toc.yml`.
- Expect: the beta.23 notes follow the beta.22 shape, and toc lists Release 12.0.0-beta.23 first.

### Gates

- `./bin/dev build`: passed (0 warnings, 0 errors).
- `./bin/dev check-version`: passed (source 12.0.0-beta.23, one prerelease ahead of v12.0.0-beta.22 on NuGet).
- Tests: none run. No code or test file changed (version property and docs only).

### Review

- Rounds: 1. Effort 1, roster `general`.
- Final counts: bug 0, suggestion 0, nit 0. All statuses are 0 open, 0 fixed, 0 wontfix.
- Disposition: **clean**. No wontfix and no escalation.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

Make no hand commits on the bump branch after the bump commit: an unattested
branch tip fails the release job's attestation gate (tw-release).
