# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ee5c2e0cc737b57556e525bd85ec4122ab5f2ad3..582e70bb530a14c20d7006943cccc86b9a695489
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending. The new initializer subscribes to enhancednavigationstart and enhancednavigationend when Blazor starts. Checked by reading blazor.web.js 11.0.1: the start event is raised in the same synchronous step as pushState and the location notification, so a read that first awaits the module import cannot get ahead of it. The end event is raised after the document is replaced. An aborted navigation raises no end event, and the shared promise stays pending until the navigation that replaced it ends. Query-only and interactive-router navigation still work because no pending promise exists there. DelayedHomeDoesNotInheritCounterTitle covers the reproduction, TestGoBack now asserts titles as well as URLs, and the wrong comment was corrected.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex now compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Clones keep the reconciler, so the rule survives a state transaction. The reconcile action re-renders route state subscribers after each navigation, so the menu button updates. Count_An_Unrecorded_Page_Above_The_Top asserts CanGoBack and StepsBack with one recorded entry, including on a clone.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Dispose_Unsubscribes_And_Drops_A_Pending_Read holds the browser read open, disposes the component, raises LocationChanged and asserts that nothing is sent. Drop_A_Read_Superseded_By_A_Newer_Render asserts that only the newer title is sent. The breadcrumb step count is covered through StepsBack.

### M4 — Severity: bug — Status: open

- Location: source/timewarp-state-plus/wwwroot/TimeWarp.State.Plus.lib.module.js:5

Violation. The new initializer ships in the TimeWarp.State.Plus package, but the package file check on master rejects it. Trigger (produced): merge this branch with origin/master and pack. Task 226 (35fc132f, merged in PR 750) added tests/timewarp-state-packaging-tests/package-files.cs. For TimeWarp.State.Plus it allows only document-title.js, download-file.js and the fingerprinted .bundle.scp.css. The existing Release build manifest TimeWarp.State.Plus.PackageAssets.json lists staticwebassets/TimeWarp.State.Plus.wohjrvzx4u.lib.module.js, which is in neither the allowed set nor IsFingerprintAsset. Found by reading the check against that manifest; no pack was run. Impact: git merges the branches without a conflict, but dev pack fails with 'TimeWarp.State.Plus contains unexpected file ...', and so does the verify-samples CI stage, which packs. Master would then be unable to pack. Fix: merge origin/master into the branch, then let IsFingerprintAsset accept 'staticwebassets/TimeWarp.State.Plus.' + 10-character fingerprint + '.lib.module.js' for TimeWarp.State.Plus. Also require that script in NupkgContent_Should_.AssertLayout with AssertStaticWebAsset, because without it the M1 bug returns silently for package consumers. Match the full Plus module name, not only the '.lib.module.js' suffix. Add the accepted path to RestrictFingerprintsToTheExpectedAssetAndPackage, and update the Design text in nupkg-content-tests.cs that names the required Plus scripts. Record a dev pack result under How to validate. Recurrence: the task 226 check itself, plus the new required-asset assertion.

## Reviewer notes

Reviewed the fix delta since round 1: fix commit 189a0917, the evidence and note commits after it, and the code they reach. That covers the JavaScript initializer and title reader, TwPageTitle, RouteState, GoBack, TwBreadcrumb, the reconciler, the test app menu, and the new unit and end-to-end tests. Compared the event handling with blazor.web.js 11.0.1, including superseded, failed, query-only and interactive-router navigation, and found no remaining path that stores one page's address with another page's title. The initializer and the reader resolve to the same module URL, so they share the pending state. The back-step rule now has one owner and is correct for an empty stack, an unrecorded page, a clone and a detached JSON copy. The new tests would fail on the regressions they target. The recorded results cover the changes with a clean build, browser smoke checks and an audit, and leave the test suites to CI. They do not cover packing, which is where the open problem is: the new packaged file conflicts with the package file check that task 226 added on master (M4). The implementer restatement matches the task. Screenshots: tw-page-title.png shows Counter and Go Back with their own addresses and no wrong Home entry. routes.png shows four matching titles and addresses, newest first. tw-breadcrumb.png shows Home and the earlier Counter address as links and the current Counter as plain text. Titles, placement and copy fit each page. Conclusion: M1, M2 and M3 are fixed, and M4 is open.
