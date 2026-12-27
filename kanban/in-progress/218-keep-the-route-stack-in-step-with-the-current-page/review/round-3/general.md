# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 582e70bb530a14c20d7006943cccc86b9a695489..2ea4d4928ec1c75ebc96c75103e8258476df1326
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/components/TwPageTitle.razor:21

Violation, fixed. An outgoing TwPageTitle recorded the next page's URL with its own title during enhanced navigation. getDocumentRoute now waits while an enhanced navigation is pending, and the Blazor initializer subscribes to the start and end events when Blazor starts. The routing code is unchanged since round 2 verified this. The packaging test now also requires the initializer in the Plus package, so package consumers get the fix.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-plus/features/routing/route-state/route-state.cs:37

Violation, fixed. CanGoBack disagreed with the GoBack rule when the current address was not recorded. FirstBackIndex now compares the top entry with the reconciler's current address, and CanGoBack, GoBack and the TwBreadcrumb step count all use it. Unchanged since round 2 verified it.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-state-plus-tests/features/routing/route-render-tests.cs:15

Opportunity, fixed. The disposal, unsubscription and superseded-read paths had no tests. Tests now cover each of them, and the breadcrumb step count is covered through StepsBack. Unchanged since round 2 verified it.

### M4 — Severity: bug — Status: fixed

- Location: tests/timewarp-state-packaging-tests/package-files.cs:100

Violation, fixed. The new Plus initializer was rejected by the package file check that task 226 added on master. origin/master 415b3083e is now merged, and IsFingerprintAsset accepts staticwebassets/TimeWarp.State.Plus.<10-character fingerprint>.lib.module.js for the Plus package only. AssertLayout requires exactly one such file, paired with _content/TimeWarp.State.Plus. RestrictFingerprintsToTheExpectedAssetAndPackage covers the accepted name, the wrong package and the wrong name, and the Design text names the initializer. The merge kept master's PackageSymbols check. The recorded dev pack after the merge passed for all seven packages. The Plus package it produced contains staticwebassets/TimeWarp.State.Plus.4v7io9lf6n.lib.module.js with the expected BasePath in its manifest.

## Reviewer notes

Reviewed the delta since round 2: commit 5246f303 (packaging tests), merge c1ed37e6 (origin/master 415b3083e) and the kanban commits around them. In the packaging tests, checked the fingerprint match, the single-initializer requirement, the manifest pairing and the wrong-package and wrong-name cases. The initializer is matched by its full packaged path. The manifest's RelativePath holds a fingerprint placeholder, so the pair is proved by the Identity and BasePath values on the same asset object. Confirmed this against the Plus package left by the recorded pack. The download-file test still fails for its intended reason, because the initializer check runs after it. For the merge, compared every non-kanban file changed since round 2 with master: only the two packaging test files differ, and both keep the initializer and embedded symbol checks. There are no conflict markers, and no references to the deleted notifier or cache interface remain outside kanban. The routing source and tests are the ones round 2 verified. The recorded results cover the change with a build, a pack and an audit after the merge, and leave the unit and end-to-end suites to CI. The implementer restatement matches the task. Screenshots: routes.png shows four matching titles and addresses, newest first, under the Go Back Page heading. tw-page-title.png shows only Go Back and Counter with their own addresses and no wrong Home entry. tw-breadcrumb.png shows Home and the earlier Counter address as links and the current Counter as plain text above the Counter heading. Its side menu still highlights Home, as round 2 noted, and this change does not touch that menu. Titles, placement and copy fit each page. Conclusion: M1 to M4 are fixed, with no new findings.
