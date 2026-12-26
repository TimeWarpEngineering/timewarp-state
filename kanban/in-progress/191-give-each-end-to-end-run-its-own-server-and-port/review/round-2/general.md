# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 58c8a7f7837f6b97815b188f0344b2e06e6b61c8..ab48add69f34191cbf1d730fa92cd7bc3efb727b
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/test-app/test-app-client/program.cs:39

Opportunity (deletion). The change had removed the only read of the client's UseHttp setting but kept everything that fed it, including a step that rewrote a tracked appsettings.json. Fixed in 5ae32bfa: the IConfiguration parameter and both callers, the appsettings key, UpdateClientAppSettings with its regex and path constant, the unused synchronous RunStep overload, the SutHost useHttp parameter and environment variable, and the server csproj property are all deleted. The Purpose and Design regions are updated. UseHttp remains in e2e.cs and on the dotnet test child, where it selects the scheme.

### M2 — Severity: nit — Status: fixed

- Location: scripts/e2e-tests.cs:7

Opportunity. The Design comment named two variables but said the test host inherits "it". Fixed in 5ae32bfa: it now reads "inherits them".

### M3 — Severity: nit — Status: wontfix

- Location: scripts/run-test-app.cs:36

Opportunity (deletion). RunTestApp still sets the UseHttp environment variable, and its Design comment at line 12 still describes it. Trigger (produced): every run of scripts/run-test-app.cs; the server it launches read this value through ConfigureServices before this change, and nothing in that process reads it now. Impact: a misleading leftover line with no effect on behavior. Fix: delete line 36 and the UseHttp mention at line 12. Recurrence: none needed for one line. Wontfix: it has no effect on the run and round 1 did not list it, so it is not worth another fix pass; delete it the next time the script is edited.

## Reviewer notes

Reviewed the fix delta 5ae32bfa and the updated work.md record, and reread the full product diff for context. M1 and M2 are resolved. A search for UseHttp found readers only in e2e.cs, the e2e dev command and the end-to-end test configuration, plus one setter with no reader in scripts/run-test-app.cs (M3, nit, wontfix). No script uses Regex, so removing that global using is safe. Both callers of ConfigureServices use the new signature. The port selection and readiness logic from round 1 is unchanged apart from the dropped useHttp argument. The recorded fix-pass E2E run failed TestGoBack in Server mode, and a rerun of the same test function on the same binaries passed 12 of 12. The failure fits GoBack running before PushRouteInfo has added the current page, so it counts from the previous entry. That is inferred from the code and log, not reproduced. The branch changes no routing source, and to-do task 218 (RR-plus-04) already tracks the weakness, so it is a CI risk and not a finding on this change. The implementer's restatement matches the task.
