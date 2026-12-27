## Session

- Implementation by Codex in the task 229 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:27:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 470a148b-e73c-403a-b773-e0ba9047b697, max-turns 200, artifacts verdict.json — 2026-12-27T12:31:02Z

## Goal (implementer restatement)

- Make all five tutorials work when followed.
- RR-consumers-01: Following any of the five tutorials gives code that does not compile or does not start.
- Take the code from the compiled samples instead of keeping a copy.
- Correct the install steps, versions and links.
- Following each tutorial in an empty folder gives a working app.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- `samples/00-state-action-handler/{auto,server,wasm}/overview.md`
- `samples/02-action-tracking/wasm/overview.md`
- `samples/03-routing/wasm/overview.md`

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

All five guides still contained separate copies of sample code. The counter guides used .NET 10 or template paths that differed from the projects. Tracking and routing asked readers to adapt another tutorial. The checkout targets net11.0 and supplies the project references, assembly scopes, generated dispatch methods and package versions.

Tested from five empty directories under ignored artifacts with separate shallow HTTPS clones of upstream 7d51d82c and SDK 11.0.101. The sample sources match this claim. Auto restored both State packages at 12.0.0-beta.26 as verified in the client project.assets.json. The development version beta.27 was absent from the public Blazor package feed.

The standalone WebAssembly hosts request a missing hot-reload settings file. Samples 00 and 02 also request PascalCase scoped stylesheet names while the generated files use kebab case. This affects styling. The HTTP Auto and Server profiles log HTTPS and section render-mode warnings. These existing sample issues did not block the interactions below. The card limits edits to the tutorials.

## Results

All five tutorials now run the compiled sample projects from a fresh checkout with the .NET 11 SDK. Each guide links directly to the relevant source files and walks through observable behavior. Auto starts the server with a published State package override so readers can run it before the next release.

### How to validate

- Smoke — start each guide in its own empty directory, run its shell block and open the listed HTTP URL. All five passed in Chromium with Playwright.
- Expect — Auto, Server and WebAssembly each show 3, then 8 and 13 on successive counter clicks.
- Expect — start the five-second and two-second actions together. Both flags turn true, only the longer action remains after 2.5 seconds, then the list clears.
- Expect — navigate Home → Counter → Weather. The table loads and the Counter breadcrumb returns to the interactive counter.
- All 44 relative Markdown links resolve on the case-sensitive filesystem.
- `./bin/dev build` passed with zero warnings and errors. Auto runs separately in the smoke check.
- Documentation only. No production or test files changed, so no file-specific test gate applied.
- `ganda repo audit --fix` passed with 44 checks passed, zero failures and four advisories. No files changed.

### Review disposition

- Round 1, effort 3, roster `general` (Claude Opus 5.6). Not disposed: 4 findings open (2 bug, 2 suggestion), 0 fixed, 0 wontfix. Fix pass needed for M1 to M4.
- Files: `review/review-framework.md`, and the host-written `review/round-1/`.

## Learnings

- Misread (review round 1, M2): the restatement copies the card's lines and does not say what "take the code from the compiled samples" means. The implementation read it as "run the sample project". The review behind the card (task 186, `repo-review/boundaries/consumers/`, RR-consumers-01) says to include the sample code in the tutorial with DocFX `[!code-csharp[Name](path)]` and to correct the package install steps by hand. The guides now have no code and no package install step.
- Files under `samples/**/*.md` are published by DocFX. A relative link that resolves on disk still fails on the site when the target is not in the `documentation/docfx.json` content or resource set (review round 1, M1).
