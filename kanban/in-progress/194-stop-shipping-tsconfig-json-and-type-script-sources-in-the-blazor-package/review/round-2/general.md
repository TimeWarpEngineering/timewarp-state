# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2dcb12e21f3c74a1bf07cd8590355ca7a64eaff7..dd723fd3ff578bd3fa1842fb07b403d2c8ad6043
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-blazor/tsconfig.json:9

Violation, now fixed. The package shipped four .js.map files whose TypeScript sources were no longer in the package, so browser dev tools could not show the source. Fix applied: "inlineSources": true, with the four tracked maps rebuilt. Recurrence: AssertBlazorSourceMaps in nupkg-content-tests.cs requires at least one map, one sourcesContent item per source, and nonempty text in each. Targeted check, run to confirm this fix: a read-only Python zipfile/JSON script compared sourcesContent with source/timewarp-state-blazor/typescript. All four maps match exactly, both in the tracked files and in artifacts/packages/TimeWarp.State.Blazor.12.0.0-beta.27.nupkg.

### M2 — Severity: nit — Status: fixed

- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:2

Opportunity, now fixed. The Purpose region did not mention the forbidden-entry checks. Purpose now covers both missing required entries and forbidden entries. Design now says the Blazor package must not give consumers a tsconfig.json or ship TypeScript source or declaration files, and that its maps embed the source text for debuggers.

## Reviewer notes

Reviewed the delta 2dcb12e2..dd723fd3: one tsconfig option, four regenerated source maps, the packaging test and the task kitchen.

Source maps: `inlineSources` is the smallest fix for M1. The delta changes no .js or .ts file, so runtime behavior is the same as in round 1. The embedded text matches the TypeScript sources exactly in both the tracked maps and the packed beta.27, and the package still has no contentFiles/, tsconfig.json or .ts entry.

Tests: the new assertion fails on a package with no maps, a map without sourcesContent, a count that differs from sources, or empty text. No existing assertion was loosened. The Purpose and Design regions now match what the file checks (M2).

Recorded gates: the results record a build with no warnings or errors, a pack with all four packaging tests passing, an audit with no failures that includes the fix pass, and a check of the packed maps. That covers the delta.

Screenshot: the title 'JavaScript Interop Test' matches the selected navigation item and the content. The count of 17 agrees with the recorded 3 to 10 to 17 run, and the button sits directly under the value it changes. It was taken before the fix pass but is still valid because the scripts did not change. The literal backticks and 'Javascript' casing are older copy on a test page this change does not touch, so I raised no finding.
