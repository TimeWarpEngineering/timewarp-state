# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2db66beac73d99f107262b17548df9faa59c49fb..4994503e32c5cdbf227f09d958ac9a827e18d4fe
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: scripts/sample-smoke.cs:144

Violation, now fixed. The packaged Auto client check passed without the client ever starting, because the prerendered heading satisfied it. The check now waits for the blazor-resource-hash localStorage entry, aborts `**/_blazor/**`, reloads, expects count 3, clicks until the count changes and expects 8. In the installed blazor.web.js (11.0.0 and 11.0.1) that entry is set only after the WebAssembly start has been awaited, so the wait is sound. The Design region explains the route, and work.md records that the check fails when the client's Main throws.

### M2 — Severity: suggestion — Status: fixed

- Location: scripts/sample-smoke.cs:177

Opportunity, now fixed. Browser errors were printed but never failed the check. PageError messages are now collected, and CheckBrowserAsync throws if any were raised or if #blazor-error-ui is visible. It runs on every browser route, and also before the reload on the Auto route.

### M3 — Severity: suggestion — Status: fixed

- Location: scripts/sample-smoke.cs:32

Opportunity, now fixed. Unrecognised projects were skipped silently. One switch now classifies every project by SDK, output type and DevServer reference. sample-04-apphost and sample-09-generator are the only build-only exclusions. An unknown project, a hosted client with no route, or a client with no dedicated host throws. Hosts are found through ProjectReference, so renaming a host no longer drops its client check. work.md records a run that failed on an unknown hosted project.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/230-make-verify-samples-start-the-samples-and-fail-on-missing-ones/work.md:32

Opportunity, now fixed. The record did not show the new unit tests running. work.md now records a filtered Fixie run in which all four SampleInputs_Should_ cases passed, with the exact command and the reason for not using ./bin/dev test.

### M5 — Severity: nit — Status: fixed

- Location: scripts/e2e-sut-host.cs:2

Opportunity, now fixed. Comments and docs did not match the code. The SutHost Purpose and Design regions name both callers, the verify-samples Design region describes the smoke script and the Chromium requirement, the Playwright comments in Directory.Packages.props sit above the right lines with a note to keep the versions aligned, and samples/overview.md and scripts/overview.md describe the startup checks.

## Reviewer notes

Reviewed the fix delta 48459e6c..4994503e against the five round 1 findings, the task, the restatement and the updated results. Read the full smoke script, the shared SutHost, the verify-samples command, every sample project file, the Auto and telemetry counter pages, and the installed blazor.web.js.

The project classification matches the tree: two consoles, three servers, five standalone WebAssembly apps, two hosted clients and two build-only projects. That gives the three servers and seven browser routes the results record. Moving the console runs from the command into the smoke script keeps their exit codes, because the script returns the failing code and the command passes it on.

The click-until-changed loop should not overshoot 8: the counter handler completes synchronously, and clicks before the handler attaches have no effect. Every host page involved has a #blazor-error-ui element for the new error check to see.

A trial merge with origin/master showed no conflicts. Master adds no sample project that the new strict classification would reject.

Conclusion: all five findings are fixed and there are no new ones. The restatement matches the task, so no misread was recorded. No gates were run in this review.
