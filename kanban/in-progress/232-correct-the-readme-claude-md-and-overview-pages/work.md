## Session

- Implementation: Codex, task 232 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:57:26Z

- Review oracle: reviewer (claude, model claude-opus-5-6), round 1, effort 1, 2026-12-27
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session bcd53a3c-1764-4ed0-bb8f-f73f58199c46, max-turns 80, artifacts verdict.json — 2026-12-27T13:59:20Z

## Goal (implementer restatement)

- Correct the readme, `claude.md` and overview pages.
- RR-consumers-06: Correct documentation that no longer matches the code (documentation drift).
- Fix the lines listed under RR-consumers-06, and remove the Mediator version from prose.
- Write the package list after task 189. If task 221 lands later, it updates the list again.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Task 228 already replaced the obsolete script calls with `./bin/dev run` and `./bin/dev pack`. Task 189 removed the inspector packages. Both exporters remain, and Policies is still packable while 221 is in backlog.

## Results

Corrected the package readme links, the sample index and the retired Redux sample announcement. The contributor guide now lists all seven packable projects and uses a positional project path for individual builds. The overview and setup guidance leave the Mediator version in Directory.Packages.props. The test client comment distinguishes the optional telemetry behavior from the core and Blazor behaviors.

### How to validate

- Smoke — Compare the package list with `IsPackable` and `PackageId` in the source projects, follow the four absolute readme links and the two changed documentation links, and compare behavior orders with the assembly markers.
- Expect — Seven package IDs match, all six targets exist, and the orders are initialization 200, transaction 300, optional telemetry 350 and render subscriptions 400. Local checks passed. The four cited guides contain no Mediator version.
- `./bin/dev build` passed with zero warnings and errors after rewording the comment to avoid TWA0054 on parenthesized numbers.
- `tests/test-app/test-app-client/mediator-behaviors.cs` contains assembly attributes and no `#if !JARIBU_MULTI` guard. The build compiled the comment-only change. No standalone test files changed. CI runs the suite.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings (build code style, CI coverage, pull request OIDC and written paths).

### Review disposition

- Round 1, effort 1, roster `general`, commit 430b60f9: `accepted-exceptions`. 0 open, 0 fixed, 1 wontfix (M1, suggestion).
- M1: ten repository-relative links remain in `readme.md`, which is also the TimeWarp.State package readme. They predate this task, and RR-consumers-06 names only the four links that start with `/`. The card limits changes to what it names, so they stay for a follow-up.
- Files: `review/review-framework.md` and `review/round-1/`.
