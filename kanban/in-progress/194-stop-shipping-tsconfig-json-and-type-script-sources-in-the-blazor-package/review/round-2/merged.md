# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2dcb12e21f3c74a1bf07cd8590355ca7a64eaff7..dd723fd3ff578bd3fa1842fb07b403d2c8ad6043
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-blazor/tsconfig.json:9

Violation, now fixed. The package shipped four .js.map files whose TypeScript sources were no longer in the package, so browser dev tools could not show the source. Fix applied: "inlineSources": true, with the four tracked maps rebuilt. Recurrence: AssertBlazorSourceMaps in nupkg-content-tests.cs requires at least one map, one sourcesContent item per source, and nonempty text in each. Targeted check, run to confirm this fix: a read-only Python zipfile/JSON script compared sourcesContent with source/timewarp-state-blazor/typescript. All four maps match exactly, both in the tracked files and in artifacts/packages/TimeWarp.State.Blazor.12.0.0-beta.27.nupkg.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:2

Opportunity, now fixed. The Purpose region did not mention the forbidden-entry checks. Purpose now covers both missing required entries and forbidden entries. Design now says the Blazor package must not give consumers a tsconfig.json or ship TypeScript source or declaration files, and that its maps embed the source text for debuggers.

## Evidence

- timewarp-state.png

## Reviewer summary

Round 2 reviewed the fix commit 435cd043 and the kitchen updates since round 1, up to dd723fd3. Both earlier findings are fixed, there are no new ones, and the disposition is clean.

- M1 (source maps pointing at missing TypeScript files): fixed. `inlineSources` is now on. All four source maps, both the tracked copies and those in the packed TimeWarp.State.Blazor beta.27, carry source text that exactly matches the TypeScript files. The packaging test now fails if a map lacks its source text.
- M2 (packaging test's Purpose and Design regions): fixed. They now state the forbidden entries and why.

The packed beta.27 still has no contentFiles/ entry, no tsconfig.json and no .ts file, so the task's done-when condition holds. The implementer's goal restatement matches the task, so there is no misread to record.

I ran no build, test, pack or audit, and relied on the recorded results for those. I did run one read-only script over the package already in artifacts/packages to check M1. I added a Review disposition section to Results in work.md and left it unstaged for the host.

Follow-ups: the branch is 78 commits behind master. The tsconfig workaround in timewarp-architecture can be dropped once a corrected package is published.
