# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 46a0a5a649fba05f64f75d217c035ab028a18f27..2db66beac73d99f107262b17548df9faa59c49fb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: scripts/sample-smoke.cs:76

Violation. The packaged Auto client check passes without the client ever starting. Trigger (produced): sample-00-auto-client/pages/Counter.razor:3 uses `@rendermode InteractiveAuto`, which prerenders, so `h1:text-is('Counter')` matches the server's HTML. On a first visit Auto also normally uses the server circuit, not WebAssembly. Targeted command, run to confirm this one suspicion: started the already-built Sample00Auto.dll in Production and ran `curl http://127.0.0.1:58231/counter`; the response held `<h1>Counter</h1>` and `Current count: 3` with no browser. Impact: a start-up fault in the only packaged WebAssembly consumer still gets through, which is the hole RR-x-05 asks to close, and Results counts this route as a rendered browser check. Fix: assert something only the running WebAssembly client can do. For example, load /counter, wait for the WebAssembly assets to download, reload in the same browser context with `**/_blazor**` requests aborted so the server circuit is unavailable, click the button, and expect the count to go from 3 to 8. Update the Design region to say why this route needs it. Recurrence: the interaction assertion itself; confirm it fails when the client's Main throws.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: scripts/sample-smoke.cs:67

Opportunity. Browser errors are printed but never fail the smoke check. Trigger: a sample renders its h1 and then throws during start-up, for example in OnAfterRenderAsync or a JavaScript initializer. PageError is only written to the console, and Blazor's own unhandled exceptions show `#blazor-error-ui` and a console error, neither of which is checked. Impact: a sample that shows the 'An unhandled error has occurred' bar passes. Fix: collect PageError messages and, after the heading or interaction check, throw E2eStepFailedException if any were raised or if `#blazor-error-ui` is visible. Recurrence: this assertion applies to every browser route in the loop.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: scripts/sample-smoke.cs:36

Opportunity. A project the checks do not recognise is skipped silently, so the command can again report success for something it did not run. Triggers: a console sample whose file name does not end in `-console.csproj` is built but never run (tools/dev-cli/endpoints/verify-samples-command.cs:112); renaming sample-04-server or sample-00-auto falls to the default arm at sample-smoke.cs:62 and drops its client check; a new hosted WebAssembly client without DevServer hits `continue`. Impact: coverage disappears with a green result, the same class of fault as RR-delivery-07. Fix: decide what to do with each discovered project in one place (console, server, standalone WebAssembly, hosted client with its host and route, or explicitly not started), list the intentional exclusions (sample-04-apphost, sample-09-generator), and fail on any project that matches nothing. Recurrence: that failure is the guard.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/230-make-verify-samples-start-the-samples-and-fail-on-missing-ones/work.md:28

Opportunity. The recorded results do not cover the new unit tests. The record says sample-inputs-tests.cs `compiled` and `runs in CI`, and no line records a `./bin/dev test` run. Impact: the card asks for a test for each missing input, and nothing shows the four tests pass. The manual fixture runs cover the command's exit code, not these tests. Fix: run `./bin/dev test` and record the outcome, including that the four SampleInputs_Should_ cases ran, under How to validate.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: scripts/e2e-sut-host.cs:2

Opportunity. Comments and docs no longer match the code. (1) scripts/e2e-sut-host.cs:2 and :6 say the host starts the published test-app server and that scripts/e2e.cs includes it; sample-smoke.cs now includes it too and starts samples with it. (2) The Design region of tools/dev-cli/endpoints/verify-samples-command.cs does not mention running the consoles, the smoke runfile, or the need for E2E to have installed Chromium. (3) Directory.Packages.props:55 has the comment about the MSTest v4 package sitting above the new Microsoft.Playwright line; it belongs directly above Microsoft.Playwright.MSTest.v4, and a note that the two versions must match (so the installed Chromium revision fits) would help. (4) samples/overview.md:5 and scripts/overview.md:7 describe verify-samples without the start-up checks or the Chromium requirement. Fix: update those texts.

## Reviewer summary

Round 1 review of task 230 at 2db66bea. Most of the card is done correctly: missing inputs now fail, samples 07 and 09 run and their exit codes count, and the three servers start in Production with the page and blazor.web.js checked. The standalone WebAssembly samples and the telemetry client are really opened in Chromium.

One bug needs a fix. The check for the packaged Auto client passes even if its WebAssembly never starts, because the heading it waits for is already in the server's HTML. I confirmed this with one targeted command: I started the already-built Sample00Auto.dll in Production and fetched /counter with curl. The response contained <h1>Counter</h1> and "Current count: 3" with no browser involved.

There are also three suggestions and one nit. Browser errors are logged but do not fail the check. Projects the script does not recognise are skipped silently. The new unit tests are recorded as compiled but not as run. Some comments and docs are out of date.

I did not run the build, tests, audit or verify-samples; I relied on the implementer's record for those. The restatement matches the task, so there is no misread to record. I added a round 1 review note to work.md and left it unstaged. The branch is 36 commits behind master, which has since changed sample 02 and routing, so verify-samples should be run again once the branch is up to date.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
