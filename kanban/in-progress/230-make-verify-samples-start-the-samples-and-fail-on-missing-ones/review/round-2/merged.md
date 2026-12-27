# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2db66beac73d99f107262b17548df9faa59c49fb..4994503e32c5cdbf227f09d958ac9a827e18d4fe
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: scripts/sample-smoke.cs:144

Violation, now fixed. The packaged Auto client check passed without the client ever starting, because the prerendered heading satisfied it. The check now waits for the blazor-resource-hash localStorage entry, aborts `**/_blazor/**`, reloads, expects count 3, clicks until the count changes and expects 8. In the installed blazor.web.js (11.0.0 and 11.0.1) that entry is set only after the WebAssembly start has been awaited, so the wait is sound. The Design region explains the route, and work.md records that the check fails when the client's Main throws.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: scripts/sample-smoke.cs:177

Opportunity, now fixed. Browser errors were printed but never failed the check. PageError messages are now collected, and CheckBrowserAsync throws if any were raised or if #blazor-error-ui is visible. It runs on every browser route, and also before the reload on the Auto route.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: scripts/sample-smoke.cs:32

Opportunity, now fixed. Unrecognised projects were skipped silently. One switch now classifies every project by SDK, output type and DevServer reference. sample-04-apphost and sample-09-generator are the only build-only exclusions. An unknown project, a hosted client with no route, or a client with no dedicated host throws. Hosts are found through ProjectReference, so renaming a host no longer drops its client check. work.md records a run that failed on an unknown hosted project.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/230-make-verify-samples-start-the-samples-and-fail-on-missing-ones/work.md:32

Opportunity, now fixed. The record did not show the new unit tests running. work.md now records a filtered Fixie run in which all four SampleInputs_Should_ cases passed, with the exact command and the reason for not using ./bin/dev test.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: scripts/e2e-sut-host.cs:2

Opportunity, now fixed. Comments and docs did not match the code. The SutHost Purpose and Design regions name both callers, the verify-samples Design region describes the smoke script and the Chromium requirement, the Playwright comments in Directory.Packages.props sit above the right lines with a note to keep the versions aligned, and samples/overview.md and scripts/overview.md describe the startup checks.

## Reviewer summary

Round 2 review of task 230 at 4994503e, covering only the changes since round 1. All five round 1 findings are fixed, and I found nothing new. The disposition is clean.

The main fix is the packaged Auto client check (M1). It now waits until the browser has loaded the WebAssembly client, reloads with the server connection blocked, clicks the button and expects the count to go from 3 to 8. The implementer recorded that this check fails when the client's Main throws, which is the fault round 1 said could get through.

The other fixes:
- Browser errors and a visible Blazor error bar now fail the check.
- A sample project with no startup rule fails instead of being skipped.
- The four missing-input tests have a recorded passing run.
- The outdated comments and docs are corrected.

I did not run the build, tests, audit or verify-samples; I relied on the implementer's record. I read the installed Blazor script to confirm that the browser storage key the new check waits for is written only after the WebAssembly client loads.

Two things to know, neither blocking:
- The branch is behind master, which has changed samples 02 and 03 since. A trial merge showed no conflicts, but CI on the merged result is the first real run of these checks against those changes.
- A comment in verify-samples-command.cs says nine samples use project references; there are now twelve such projects. The comment predates this task, so I did not raise it.

I added the round 2 result and disposition to work.md and left it unstaged.
