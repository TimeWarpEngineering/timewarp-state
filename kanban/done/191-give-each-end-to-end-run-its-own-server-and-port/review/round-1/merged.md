# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fc36ae33326d6aba6e5ef74c68955865ae7fc878..58c8a7f7837f6b97815b188f0344b2e06e6b61c8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/test-app/test-app-client/program.cs:39

Opportunity (deletion). This change removed the only read of the UseHttp configuration value, `configuration.GetValue<bool>("UseHttp")`, and left everything that feeds it. Trigger (produced): every dev e2e run still executes Update-ClientAppSettings, which edits the tracked tests/test-app/test-app-client/wwwroot/appsettings.json for a setting nothing reads. Impact: a run with UseHttp=false dirties the worktree for no effect, the step fails the run if the dead key is missing, and the code implies the client still chooses its scheme from config. Fix: delete the unused `IConfiguration configuration` parameter of ConfigureServices and update its two callers (client program.cs:30, server program.cs:33). Delete the `UseHttp` key in the client appsettings.json. Delete UpdateClientAppSettings and UseHttpSettingRegex in scripts/e2e-build.cs, with the ClientAppSettingsPath constant and the step call in scripts/e2e.cs:84. Delete the UseHttp environment variable and `useHttp` parameter in scripts/e2e-sut-host.cs (lines 31, 42, 55, 66). Delete the unused UseHttp MSBuild property in test-app-server.csproj:8. Update the Purpose and Design regions that mention the client-settings step. Keep UseHttp in e2e.cs and on the dotnet test child, where it still selects the URL scheme. Recurrence: enabling IDE0060 (unused parameter) would flag the leftover parameter.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: scripts/e2e-tests.cs:7

Opportunity. The edited Design comment reads "UseHttp and SutPort are set only on the dotnet test child; the test host inherits it". Trigger (produced): the comment now names two variables but keeps the singular pronoun. Impact: it is unclear which variable the test host inherits. Fix: change "inherits it" to "inherits them". Recurrence: none needed, wording only.

## Reviewer summary

Round 1 of task 191, one general reviewer. RR-delivery-01 is fixed. Each run picks a free loopback port and passes it to Playwright as SutPort. The run counts as ready only when its own server process prints `Now listening on: <requested URL>`. A process that exits, before readiness or during the tests, fails the run. I found no correctness bugs.

Two findings are open:
- M1 (suggestion): this change removed the only code that read the client's UseHttp setting. The e2e script still rewrites a tracked appsettings.json for it, and an unused IConfiguration parameter remains.
- M2 (nit): one Design comment says "it" where two variables are meant.

The implementer's restatement matches the task, so I recorded no misread. I ran no gates or targeted commands. I relied on the recorded results: a clean build, 12 of 12 E2E tests on port 34799, a port-collision smoke test that exited 134, and an audit with 0 failures.

One risk to watch in CI: the old HTTP probe also warmed up the server, so the first Playwright test now makes the first request to a cold one. The recorded local run passed that way. The recorded E2E run used http only; https was not exercised.

## Reviewer detail

fix pass needed for open findings M1, M2
