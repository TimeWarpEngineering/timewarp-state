# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** `git diff master...HEAD` — `source/Directory.Build.props`, `Directory.Packages.props`, task.md record

## Summary

The change moves `<Version>` in `source/Directory.Build.props` from `12.0.0-beta.19` to `12.0.0-beta.20`
(hyphen suffix, one bump, no second literal; `TimeWarpStateVersion` in `msbuild/repository.props` derives
from it). The second commit is the `ganda repo audit --fix` result: five dev-only TimeWarp pins moved one
prerelease step (Amuru/Amuru.Tools beta.11, Build.Tasks 2.0.1-beta.2, Nuru/Nuru.DevCli 4.0.0-beta.18).
Audit-fix output is the intended baseline. The implementer records a passing `./bin/dev build` after the pin
fix, a passing dev CLI self-install on the new Nuru/Amuru pins, `./bin/dev check-version` safe to release,
and audit 43/0/0. Risk is low. The goal restatement matches the task brief.

What ships since the `v12.0.0-beta.19` tag (read with `git log`/`git diff v12.0.0-beta.19 master -- source/`):
Purpose comment regions added to the shipped JS/TS static assets and dev-only pin bumps. Nothing a
consumer sees.

## Issues

### Issue 1 — Severity: nit
- File: documentation/release-notes/toc.yml:1
- Description: Every earlier 12.0.0 beta bump (beta.18 in b4a19510, beta.19 in e14413c5) added
  `documentation/release-notes/release12.0.0-beta.N.md` and a `toc.yml` entry in the same commit. This
  release adds none, so the docs site's release-notes list stops at beta.19 while beta.20 ships. The task
  brief does not ask for notes and no repo rule requires them.
- Suggestion: add a short `release12.0.0-beta.20.md` ("no consumer-facing changes; Purpose comments in
  shipped JS; dev-only pin updates") and a toc entry, or have the wave release brief say whether notes are
  expected.
- Status: open
