# Test or delete the test app pages that no test opens, and delete unused files

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 197
- 207

## Checklist

- [ ] **RR-consumers-04:** Eight test app pages are opened by no test.
- [ ] **RR-consumers-05:** Delete code and files that nothing uses.

## What to do

task 197 covers `ServerSidePersistenceTestPage`. Decide the other seven one by one. For render decisions, test either these pages or sample 06, and delete the other set. Then delete the four analyzer fixtures, the three unused types with their import, the `UseHttp` property
and the old reports. Keep the JavaScript bridge in sample 03, the Bootstrap files and the documentation images.

## Findings

### RR-consumers-04

- **Where:** `tests/test-app/test-app-client/pages/`: `should-render-test-page/`, `should-render-state-triggers-test-page/`, `ActiveActionsPage.razor`, `CustomInputExamplePage.razor`, `ServerSidePersistenceTestPage.razor`, `WasmWeatherForecastsPage.razor`, `ServicesPage.razor`; and `features/clone-test/pages/ClonablePage.razor`
- **Final wording:** No test opens the eight pages. `ServerSidePersistenceTestPage` gets a test first, because RR-x-04 needs one. The other pages are decided one by one in that task.
- **Fix:** decide per page. Write an end-to-end test for `ServerSidePersistenceTestPage`, because RR-plus-02 needs one. For render decisions, point a test at sample 06 or at these pages, and delete the other set. Delete the rest unless someone uses them.

### RR-consumers-05

- **Final wording:** Part of the list is in use or published: the JavaScript bridge in sample 03, the Bootstrap files and the documentation images. Fix: Delete the four analyzer fixtures, the three unused types with their import, the unread `UseHttp` property and the old reports.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T45 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
