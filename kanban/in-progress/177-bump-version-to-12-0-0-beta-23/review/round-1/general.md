# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/177-bump-version-to-12-0-0-beta-23` vs `master` (`source/Directory.Build.props`, `documentation/release-notes/release12.0.0-beta.23.md`, `documentation/release-notes/toc.yml`)

## Summary

The change sets `<Version>` in `source/Directory.Build.props` to `12.0.0-beta.23` and adds release notes plus the first `toc.yml` entry. That is the only product delta. The implementer restatement matches the original task: one version literal, notes in the beta.22 shape that summarize `v12.0.0-beta.22..origin/master`, no other product change, and no release cut. The notes' task 176 claims match `IngestSchema`, the ingest documents, the three writers, the inspector endpoints, the telemetry and Wasm compile links, and the App and Hosting retirement readmes. The pin lines match `624b0887` (`TimeWarp.Amuru` / `TimeWarp.Amuru.Tools` `3.0.0-beta.12` → `3.0.0-beta.14`, `TimeWarp.Nuru` / `TimeWarp.Nuru.DevCli` `4.0.0-beta.21` → `4.0.0-beta.22`). Those packages are referenced from the dev CLI and tests, not from a shipped project. Recorded `./bin/dev build` and `./bin/dev check-version` cover this docs-and-version change. No gates were re-run.

## Issues

None.
