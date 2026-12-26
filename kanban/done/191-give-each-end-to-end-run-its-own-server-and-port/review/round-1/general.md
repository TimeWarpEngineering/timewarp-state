# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fc36ae33326d6aba6e5ef74c68955865ae7fc878..58c8a7f7837f6b97815b188f0344b2e06e6b61c8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/test-app/test-app-client/program.cs:39

Opportunity (deletion). This change removed the only read of the UseHttp configuration value, `configuration.GetValue<bool>("UseHttp")`, and left everything that feeds it. Trigger (produced): every dev e2e run still executes Update-ClientAppSettings, which edits the tracked tests/test-app/test-app-client/wwwroot/appsettings.json for a setting nothing reads. Impact: a run with UseHttp=false dirties the worktree for no effect, the step fails the run if the dead key is missing, and the code implies the client still chooses its scheme from config. Fix: delete the unused `IConfiguration configuration` parameter of ConfigureServices and update its two callers (client program.cs:30, server program.cs:33). Delete the `UseHttp` key in the client appsettings.json. Delete UpdateClientAppSettings and UseHttpSettingRegex in scripts/e2e-build.cs, with the ClientAppSettingsPath constant and the step call in scripts/e2e.cs:84. Delete the UseHttp environment variable and `useHttp` parameter in scripts/e2e-sut-host.cs (lines 31, 42, 55, 66). Delete the unused UseHttp MSBuild property in test-app-server.csproj:8. Update the Purpose and Design regions that mention the client-settings step. Keep UseHttp in e2e.cs and on the dotnet test child, where it still selects the URL scheme. Recurrence: enabling IDE0060 (unused parameter) would flag the leftover parameter.

### M2 — Severity: nit — Status: open

- Location: scripts/e2e-tests.cs:7

Opportunity. The edited Design comment reads "UseHttp and SutPort are set only on the dotnet test child; the test host inherits it". Trigger (produced): the comment now names two variables but keeps the singular pronoun. Impact: it is unclear which variable the test host inherits. Fix: change "inherits it" to "inherits them". Recurrence: none needed, wording only.

## Reviewer notes

Reviewed the product diff in ae2b243e (scripts/e2e.cs, e2e-sut-host.cs, e2e-tests.cs, test-app-client/program.cs) and the code it reaches: the server entry point and its logging settings, the client integration test convention, the E2E configuration, launch settings, run-test-app.cs, and the CI workflow.

Readiness: Microsoft.Hosting.Lifetime logs at Information in both server appsettings files, so the listening line is always printed. The match is exact on the requested URL and reads only this child's stdout. WaitUntilReadyAsync waits on the announcement or the process exit, then checks for exit, so a server that dies fails the run. If another process takes the port between selection and bind, the recorded smoke test shows the server exits with address in use and the run fails, which meets the Done-when condition. ThrowIfExited after the tests stops a pass being recorded when the server died during the run.

Client base address: the HttpClient is scoped and now uses NavigationManager.BaseUri. Its consumers are action handlers. The integration tests register their own HttpClient and do not call Program.ConfigureServices. No fixed 7011 remains in the runner or client. The remaining uses are the manual launch profile, a comment describing that profile in run-command.cs, and the default in the E2E configuration.

Conclusion: the behavior is correct and matches both the task and the implementer's restatement. The change left the UseHttp client setting and its rewrite step dead (M1), and one comment has a wrong pronoun (M2). The recorded results cover the change over http.
