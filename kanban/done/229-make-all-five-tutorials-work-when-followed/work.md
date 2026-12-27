## Session

- Implementation by Codex in the task 229 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:27:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 470a148b-e73c-403a-b773-e0ba9047b697, max-turns 200, artifacts verdict.json — 2026-12-27T12:31:02Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T12:39:59Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:01:22Z
- Conflict: ci found origin/master (2063c2860) conflicting in samples/02-action-tracking/wasm/overview.md, samples/03-routing/wasm/overview.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T12:54:46Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:05:23Z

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
- Round 2: Done
- Round 3: Blocked — open M7
- Round 4: Done
## Notes

### Initial implementation

All five guides still contained separate copies of sample code. The counter guides used .NET 10 or template paths that differed from the projects. Tracking and routing asked readers to adapt another tutorial. The checkout targets net11.0 and supplies the project references, assembly scopes, generated dispatch methods and package versions.

Tested from five empty directories under ignored artifacts with separate shallow HTTPS clones of upstream 7d51d82c and SDK 11.0.101. The sample sources match this claim. Auto restored both State packages at 12.0.0-beta.26 as verified in the client project.assets.json. The development version beta.27 was absent from the public Blazor package feed.

The standalone WebAssembly hosts request a missing hot-reload settings file. Samples 00 and 02 also request PascalCase scoped stylesheet names while the generated files use kebab case. This affects styling. The HTTP Auto and Server profiles log HTTPS and section render-mode warnings. These existing sample issues did not block the interactions below. The card limits edits to the tutorials.

### Fix pass after round 1

- M1 and M2. Replace checkout instructions and unpublished file links with template commands, package installation and DocFX includes. The fresh projects exposed a dependency on IPersistenceService in the published Plus package. Both Plus guides now register it before building the host.
- M3. Auto creates a template project with explicit package versions. Marking the generator private in the client cleared the server's TWM011 warnings.
- M4. Removed the conflicting routing prompt. The routing tutorial now builds Sample03Wasm independently.

## Results

The five tutorials now build standalone .NET 11 apps from an empty directory. Each guide installs published State and Mediator packages and shows the compiled sample files through DocFX includes. The tracking and routing guides explain the extra service registration required by Plus 12.0.0-beta.26. The routing guide replaces the separate agent instructions.

### How to validate

- Smoke — in five empty directories outside the repository, run each guide's setup block, copy the included sources to the indicated paths, apply the documented package-specific edits and run the final command. Tested with SDK 11.0.101, NuGet.org packages and Playwright in Chromium. All five passed.
- Expect — Auto, Server and WebAssembly each show 3, then 8 and 13 on successive counter clicks.
- Expect — start the five-second and two-second actions together. Both flags turn true, only the longer action remains after 2.5 seconds, then the list clears.
- Expect — navigate Home → Counter → Weather. The table loads and the Counter breadcrumb returns to the interactive counter.
- `dotnet docfx build documentation/docfx.json` succeeded. All 38 includes rendered with no warnings from these guides. Three unrelated InvalidFileLink warnings remain in the persistence, notifications and telemetry readmes.
- `./bin/dev build` passed with zero warnings and errors.
- Documentation only. No test files changed or named by findings, so no file-specific test gate applied.
- `ganda repo audit --fix` passed with 44 checks passed, zero failures and four advisories. No files changed.

### Fix pass 3 validation

Integrated origin/master at 2063c2860 into the task branch to resolve both tutorial conflicts. The includes supply the Plus extensions import and routing registration. Both guides explain why the reconciler is needed and retain the separate persistence step for beta.26.

- `./bin/dev build` passed with zero warnings and errors after refreshing the CLI.
- `docfx build documentation/docfx.json` (2.82.0) rendered both guides with the routing calls. Only the three unrelated link warnings above remain. No standalone test files cover these guides.
- Smoke — repeated both setup blocks in empty folders, copied the included files, added persistence and ran `dotnet run --launch-profile http` for each app with Playwright in Chromium.
- Expect — tracking passed. Only FiveSecond remained after 2.5 seconds and the list then cleared. Routing passed. Weather loaded its table and the Counter breadcrumb returned to the counter.
- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings about code style, OIDC scope and unmatched paths. No files changed.

### Fix pass 4 validation

M7. Corrected the routing guide to match the sample's startup code. The tracking guide still describes its explicit Plus assembly scan.

- `./bin/dev build` passed with zero warnings and errors. This prose change touched no test files and M7 named none.
- Smoke — ran `docfx build documentation/docfx.json` and inspected the rendered routing guide beside the sample's `Program.cs` and the Plus extension method.
- Expect — the paragraph below startup code credits `AddTimeWarpStateRouting()` with registering both `RouteState` and the reconciler. Confirmed in HTML. DocFX reported three unrelated link warnings and no errors.
- `ganda repo audit --fix` passed with 44 checks passed, zero failures and four notices covering code style, task 224, OIDC scope and unmatched paths. No files changed.

### Review disposition

- Round 1, effort 3, roster `general` (Claude Opus 5.6). Not disposed: 4 findings open (2 bug, 2 suggestion), 0 fixed, 0 wontfix. Fix pass needed for M1 to M4.
- Round 2, effort 2, roster `general` (Claude Opus 5.6). Disposition: accepted-exceptions. Final counts: 0 open, 4 fixed (2 bug, 2 suggestion: M1 to M4), 2 wontfix (2 nit: M5, M6).
- M5 wontfix: the guides pin State 12.0.0-beta.26 and Mediator 15.0.0-beta.13, and nothing bumps those versions at a release. The pins are the versions the guides were tested with. Bump them and drop the two Plus notes when beta.27 is on NuGet.org.
- M6 wontfix: `documentation/docfx.json` still excludes `samples/**/ai.prompt.md`, and no such file is left. It has no effect on the site.
- Round 3, effort 1, roster `general` (Claude Opus 5.6), on the master merge (aa85e7b9). Not disposed: 1 open (1 suggestion: M7), 4 fixed (M1 to M4), 2 wontfix (M5, M6). Fix pass needed for M7.
- M7, open at round 3 and fixed in 7dbd06f4: `samples/03-routing/wasm/overview.md:55` said scanning the Plus assembly registers `RouteState`. The included `Program.cs` calls `AddTimeWarpState()` with no assemblies, so `AddTimeWarpStateRouting()` is what registers it.
- Round 4, effort 1, roster `general` (Claude Opus 5.6), on the M7 fix (7dbd06f4). Disposition: accepted-exceptions. Final counts: 0 open, 5 fixed (2 bug, 3 suggestion: M1 to M4, M7), 2 wontfix (2 nit: M5, M6).
- Files: `review/review-framework.md`, `review/disposition.md`, and the host-written `review/round-1/` to `review/round-4/`.

## Learnings

- Misread (review round 1, M2): the restatement copies the card's lines and does not say what "take the code from the compiled samples" means. The implementation read it as "run the sample project". The review behind the card (task 186, `repo-review/boundaries/consumers/`, RR-consumers-01) says to include the sample code in the tutorial with DocFX `[!code-csharp[Name](path)]` and to correct the package install steps by hand. At round 1 the guides had no code and no package install step. The fix pass (7d8a01d9) restored both.
- Files under `samples/**/*.md` are published by DocFX. A relative link that resolves on disk still fails on the site when the target is not in the `documentation/docfx.json` content or resource set (review round 1, M1).
