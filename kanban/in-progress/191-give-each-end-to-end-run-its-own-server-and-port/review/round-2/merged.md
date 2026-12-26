# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 58c8a7f7837f6b97815b188f0344b2e06e6b61c8..ab48add69f34191cbf1d730fa92cd7bc3efb727b
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/test-app/test-app-client/program.cs:39

Opportunity (deletion). The change had removed the only read of the client's UseHttp setting but kept everything that fed it, including a step that rewrote a tracked appsettings.json. Fixed in 5ae32bfa: the IConfiguration parameter and both callers, the appsettings key, UpdateClientAppSettings with its regex and path constant, the unused synchronous RunStep overload, the SutHost useHttp parameter and environment variable, and the server csproj property are all deleted. The Purpose and Design regions are updated. UseHttp remains in e2e.cs and on the dotnet test child, where it selects the scheme.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: scripts/e2e-tests.cs:7

Opportunity. The Design comment named two variables but said the test host inherits "it". Fixed in 5ae32bfa: it now reads "inherits them".

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: scripts/run-test-app.cs:36

Opportunity (deletion). RunTestApp still sets the UseHttp environment variable, and its Design comment at line 12 still describes it. Trigger (produced): every run of scripts/run-test-app.cs; the server it launches read this value through ConfigureServices before this change, and nothing in that process reads it now. Impact: a misleading leftover line with no effect on behavior. Fix: delete line 36 and the UseHttp mention at line 12. Recurrence: none needed for one line. Wontfix: it has no effect on the run and round 1 did not list it, so it is not worth another fix pass; delete it the next time the script is edited.

## Reviewer summary

Round 2 of task 191, one general reviewer, on the fix delta 5ae32bfa. Nothing is open.

- M1 is fixed: the settings rewrite, its helpers, the dead client key, the unused configuration parameter, the server flag and the unused MSBuild property are gone. Nothing still references them.
- M2 is fixed: the comment now says "inherits them".
- M3 is new, a nit I marked wontfix: scripts/run-test-app.cs still sets UseHttp, which the server it launches no longer reads. The line has no effect, so it is not worth another fix pass.

Risk to watch in CI: the full `dev e2e` run in the fix pass failed, 11 of 12. TestGoBack landed on CounterPage instead of JavaScriptInteropPage. The implementer then reran the same test function on the same binaries and got 12 of 12, but recorded no cause. From the code and the log, the likely cause is a timing gap in RouteState: GoBack counts from the top of the route stack, and the test can click before the current page has been added. I did not reproduce it. This change does not touch the routing code, and to-do task 218 (RR-plus-04) already covers that weakness, so I raised no finding. If CI's e2e job goes red on TestGoBack, suspect this first. It can recur until 218 lands.

The implementer's restatement matches the task, so there is no misread to record. I ran no build, tests, audit or targeted command. I read the recorded results and the implementer's saved logs: the build had 0 errors, the audit had 0 failures and 4 warnings, and the client settings file still matches its recorded checksum. HTTPS was not exercised.

I added the review disposition to work.md and wrote review/disposition.md (accepted-exceptions). Both are left unstaged for the host.
