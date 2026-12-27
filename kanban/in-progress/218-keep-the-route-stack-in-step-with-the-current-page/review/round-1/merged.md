# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d2d009750b4df8405845b086d91d8a34f8612f26..ee5c2e0cc737b57556e525bd85ec4122ab5f2ad3
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation. An outgoing TwPageTitle records the next page's URL with its own title, which is the RR-plus-08 defect. Trigger (produced): a host with a static Router and per-page interactivity, such as tests/test-app. blazor.web.js calls history.pushState, then notifies the interactive runtimes, and only then fetches the new page. LocationChanged therefore fires while the old page is alive and document.title is still the old title. OnLocationChanged waits one Task.Yield, which does not wait for the fetch, then renders. ReadRouteAsync returns the new href with the old title, and every guard passes because both URLs agree. Impact: if the destination has an interactive TwPageTitle, the entry is wrong until that page corrects it. If the destination is static (Home, Weather Static) or has no TwPageTitle (Services), nothing corrects it. Targeted command and reason: to check this one suspected bug I ran the already-built Test.App.Server.dll on port 5371 with a playwright-cli script. On WebAssembly, Counter > Home > Go Back Page gave 'Go Back Page (/GoBackPage) | Counter Page (http://localhost:5371/) | Counter Page (/CounterPage)'. The Server pass did not show it on localhost, where the result depends on timing. The master version recorded only on first render, so this component did not do this before. Fix: do not record while an enhanced navigation is pending. blazor.web.js dispatches enhancednavigationstart, enhancednavigationend and enhancedload, so the script module could report a pending navigation, with the read retried once it ends. Guard the read in OnAfterRenderAsync, not only OnLocationChanged: ReconcileRouteStack also re-renders pages subscribed to RouteState (GoBackPage) in the same window. Keep query-only and same-page parameter changes working, and correct the comment that says the router disposes the outgoing title first. Recurrence: an end-to-end case with a delayed response that goes Counter > Home > Go Back Page and asserts titles as well as URLs; go-back-page-tests.cs asserts only the '(url)' part today.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation. CanGoBack disagrees with the new GoBack rule. GoBack now treats the top entry as one step back when the current address is not recorded, so it navigates with a single entry on the stack. CanGoBack is still RouteStack.Count > 1. Trigger (produced, found by reading the code): in the test app, open Home (static, not recorded), go to Counter, then to Services, which has no TwPageTitle. The stack is [Counter] and the address is /services. GoBack() would go to Counter, but CanGoBack is false, so NavMenu.razor:18 disables the back button. The same happens briefly while any second page is waiting for its title. Impact: a public property that says whether back works gives the wrong answer, and the user cannot go back. Fix: use one rule for both, for example a shared helper that takes the current address and returns the first back index, used by GoBack, CanGoBack and the TwBreadcrumb step count, which repeats the same comparison at TwBreadcrumb.razor:62. RouteState has no NavigationManager today, so the current address must come from the reconciler or a parameter. Recurrence: assert CanGoBack in Count_An_Unrecorded_Page_Above_The_Top with one recorded entry.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity. The riskiest new code has no test. The TwPageTitle test calls OnAfterRenderAsync directly three ways (unchanged, late title, new URL). Nothing covers OnLocationChanged, unsubscribing on Dispose, dropping a result after disposal, or dropping a superseded read through RenderVersion. The changed breadcrumb step count is also untested when the current address is not recorded; tw-breadcrumb-style-tests.cs checks only CSS and class names. Trigger (produced): any later edit to these paths. Impact: a regression such as M1 passes the suite. Fix: hold the JS read open with a TaskCompletionSource in TitleJsRuntime, then assert that nothing is sent when the component is disposed or a newer render starts first. Add a test that LocationChanged after Dispose does nothing, and cover the breadcrumb step count through the shared rule from M2. Recurrence: these tests.

## Evidence

- evidence/tw-breadcrumb.png
- evidence/routes.png

## Reviewer summary

Round 1 review of task 218 at ee5c2e0c. Three findings are open, so this needs a fix pass.

The constructor change, the single script read, the stale-read check in the PushRouteInfo handler, the GoBack counting and the deletions all match the card. The implementer restatement matches the original task, so there is no misread to record.

M1 (bug): the new TwPageTitle can permanently store one page's URL with another page's title, which is the RR-plus-08 defect this task set out to remove. With a static router, Blazor raises LocationChanged before it fetches the next page. The old page's title component is still alive and records the new address with its own title. I reproduced it in the already-built test app on WebAssembly: Counter, then Home, then Go Back Page shows 'Counter Page (http://localhost:5371/)'.

M2 (bug): CanGoBack still uses the old rule, so the test app's back button is disabled in a case where GoBack would now work.

M3 (suggestion): the new location-change, disposal and superseded-read code, and the breadcrumb step count, have no tests.

Checks: I read the diff, call sites, tests, recorded results and both screenshots. I ran one targeted command for M1: the existing Release test app on port 5371 with a short Playwright script. I did not run a build, test suite, audit or hook. The server was stopped with a pkill on the relative path of Test.App.Server.dll, which would also have matched another copy started with the same relative path; none is running now. The implementer's record leaves the unit tests to CI, so CI must be green before merge. The branch is 72 commits behind master, and a trial merge showed no conflicts.

Follow-up to know about: with the notifier gone, statically rendered pages (Home, Weather Static) and pages without TwPageTitle (Services) are no longer recorded. That follows from the card's instruction to delete it. I added a short round 1 note to the Results in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
