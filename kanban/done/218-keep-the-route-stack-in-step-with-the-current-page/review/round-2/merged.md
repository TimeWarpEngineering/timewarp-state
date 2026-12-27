# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ee5c2e0cc737b57556e525bd85ec4122ab5f2ad3..582e70bb530a14c20d7006943cccc86b9a695489
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending. The new initializer subscribes to enhancednavigationstart and enhancednavigationend when Blazor starts. Checked by reading blazor.web.js 11.0.1: the start event is raised in the same synchronous step as pushState and the location notification, so a read that first awaits the module import cannot get ahead of it. The end event is raised after the document is replaced. An aborted navigation raises no end event, and the shared promise stays pending until the navigation that replaced it ends. Query-only and interactive-router navigation still work because no pending promise exists there. DelayedHomeDoesNotInheritCounterTitle covers the reproduction, TestGoBack now asserts titles as well as URLs, and the wrong comment was corrected.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex now compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Clones keep the reconciler, so the rule survives a state transaction. The reconcile action re-renders route state subscribers after each navigation, so the menu button updates. Count_An_Unrecorded_Page_Above_The_Top asserts CanGoBack and StepsBack with one recorded entry, including on a clone.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Dispose_Unsubscribes_And_Drops_A_Pending_Read holds the browser read open, disposes the component, raises LocationChanged and asserts that nothing is sent. Drop_A_Read_Superseded_By_A_Newer_Render asserts that only the newer title is sent. The breadcrumb step count is covered through StepsBack.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-state-plus/wwwroot/TimeWarp.State.Plus.lib.module.js:5

Violation. The new initializer ships in the TimeWarp.State.Plus package, but the package file check on master rejects it. Trigger (produced): merge this branch with origin/master and pack. Task 226 (35fc132f, merged in PR 750) added tests/timewarp-state-packaging-tests/package-files.cs. For TimeWarp.State.Plus it allows only document-title.js, download-file.js and the fingerprinted .bundle.scp.css. The existing Release build manifest TimeWarp.State.Plus.PackageAssets.json lists staticwebassets/TimeWarp.State.Plus.wohjrvzx4u.lib.module.js, which is in neither the allowed set nor IsFingerprintAsset. Found by reading the check against that manifest; no pack was run. Impact: git merges the branches without a conflict, but dev pack fails with 'TimeWarp.State.Plus contains unexpected file ...', and so does the verify-samples CI stage, which packs. Master would then be unable to pack. Fix: merge origin/master into the branch, then let IsFingerprintAsset accept 'staticwebassets/TimeWarp.State.Plus.' + 10-character fingerprint + '.lib.module.js' for TimeWarp.State.Plus. Also require that script in NupkgContent_Should_.AssertLayout with AssertStaticWebAsset, because without it the M1 bug returns silently for package consumers. Match the full Plus module name, not only the '.lib.module.js' suffix. Add the accepted path to RestrictFingerprintsToTheExpectedAssetAndPackage, and update the Design text in nupkg-content-tests.cs that names the required Plus scripts. Record a dev pack result under How to validate. Recurrence: the task 226 check itself, plus the new required-asset assertion.

## Evidence

- evidence/tw-breadcrumb.png
- evidence/tw-page-title.png
- evidence/routes.png

## Reviewer summary

Round 2 review of task 218 at 582e70bb, covering the changes since round 1. M1, M2 and M3 are fixed. One new bug, M4, is open, so this needs one more fix pass.

M4: the M1 fix adds a new file to the TimeWarp.State.Plus package, the Blazor initializer TimeWarp.State.Plus.lib.module.js. Task 226 landed on master at 18:26 today, before the fix commit, and makes packing fail on any package file it does not list. The initializer is not listed there. Git merges the two branches without a conflict, but the merged tree will fail when verify-samples packs. The branch is 77 commits behind master and does not contain that check yet, so the fix pass must merge origin/master first.

M1: I compared the fix with blazor.web.js 11.0.1. Blazor raises its navigation-start event in the same step that changes the address, and its end event after the new document is in place. The title read therefore waits for the new title. A cancelled navigation stays pending until the one that replaced it ends. M2: CanGoBack, GoBack and the breadcrumb now share one rule. M3: the requested tests exist and check the right behaviour.

Checks: I read the fix diff, the affected call sites, the new tests, the recorded results, the packaging check on master and the asset manifest from the existing build. I ran no build, test suite, audit, hook or app. M4 comes from reading the check against that manifest, not from running a pack.

The implementer's record leaves the unit and end-to-end tests to CI, so CI must be green before merge. I found no mismatch between the implementer's restatement and the task. I added a round 2 note to Results in work.md.

Screenshots: all three pages look right. In tw-breadcrumb.png the side menu still highlights Home while Counter is open. That is most likely the template's 0.15 second highlight fade caught mid-way, and this change does not touch that menu.

## Reviewer detail

fix pass needed for open findings M4
