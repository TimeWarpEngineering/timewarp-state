# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b6e0ca66086c45afc41bcbfdbd896fbcd5305ef6..ebeab4cdcd5a31ad23465cbf01d7b6e135eda5e6
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: tests/test-app/test-app-client/_imports.razor:4

Opportunity. Two imports lost their only user in this change and were left behind. Trigger (produced): `@using System.Text.RegularExpressions` at _imports.razor:4 was used only by InputColor.razor, and `global using System.Runtime.Serialization;` at tests/test-app/test-app-client/global-usings.cs:46 was used only by the [IgnoreDataMember] in basic-object-with-ignore.cs. A search of tests/test-app at master and at HEAD shows no other user of either namespace. Impact: no behavior change, but the card asks to delete the unused types with their import, and these are dead imports of the same kind. Fix: delete both lines and rebuild. Recurrence: an unused-using diagnostic such as IDE0005 could report the C# case; I did not check whether it is practical for this repo.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: documentation/dev-ops/releasing.md:50

Opportunity, documentation drift. The page gives `analysis/` as an example of a path the push filter leaves out, and this change deletes every file in that folder. Trigger (produced): a reader follows releasing.md and looks for a folder that no longer exists. Impact: a stale example only; the rule that only kanban/ is exempt is still right. Fix: remove `analysis/` from the parenthetical and keep `documentation/`. Recurrence: none proposed for a single prose example.

## Evidence

- server-side-persistence-test-page.png

## Reviewer summary

Round 1 found the change correct and matching the card, with two small leftovers from the deletions still open as nits.

What I checked:
- **Deletions:** The four ANALYZER_TEST fixtures, InputColor, PurpleCounter, BasicObjectWithIgnore, the Color.Components import and the two analysis reports are gone. No tracked file outside kanban/ still names the deleted types or reports.
- **UseHttp:** The unread project property was already removed in 5ae32bfa. The UseHttp environment setting that remains is in use.
- **Pages:** client-page-tests.cs opens all six kept pages. The two should-render page sets were already deleted in d0120b32, and a sample 06 test covers render decisions.
- **Audit baseline:** The only entry removed belongs to the deleted file, so no check was weakened.
- **Restatement:** The implementer's goal matches the task, so there is no misread to record.

Open nits:
- **M1:** Two namespace imports that only the deleted types used are still there.
- **M2:** releasing.md still gives the deleted analysis/ folder as an example path.

I ran no build, test or audit; I relied on the recorded results: a clean build, 20 of 20 Chromium tests, and an audit with 45 passes and 4 warnings. I added a short Review section to work.md and left it unstaged. It needs the final disposition after the fix pass. The branch is behind master, but a trial merge showed no conflicts.

## Reviewer detail

fix pass needed for open findings M1 M2
