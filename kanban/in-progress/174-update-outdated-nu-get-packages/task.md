# Update outdated NuGet packages

## Description

`ganda nuget outdated` on 2026-12-09 reports 14 outdated packages in
`Directory.Packages.props`: 13 patch bumps and 1 minor. Move every one to the
latest stable version.

| Package | Current | Target |
|---------|---------|--------|
| Aspire.Hosting | 17.0.0 | 17.0.1 |
| Aspire.Hosting.AppHost | 17.0.0 | 17.0.1 |
| Aspire.Hosting.Dotnet | 17.0.0 | 17.0.1 |
| Microsoft.AspNetCore.Components.Web | 11.0.0 | 11.0.1 |
| Microsoft.AspNetCore.Components.WebAssembly | 11.0.0 | 11.0.1 |
| Microsoft.AspNetCore.Components.WebAssembly.DevServer | 11.0.0 | 11.0.1 |
| Microsoft.AspNetCore.Components.WebAssembly.Server | 11.0.0 | 11.0.1 |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.0 | 11.0.1 |
| Microsoft.AspNetCore.TestHost | 11.0.0 | 11.0.1 |
| Microsoft.Extensions.DependencyInjection | 11.0.0 | 11.0.1 |
| Microsoft.Extensions.Logging.Configuration | 11.0.0 | 11.0.1 |
| System.Security.Cryptography.Pkcs | 11.0.0 | 11.0.1 |
| Microsoft.NET.Test.Sdk | 18.12.0 | 18.13.0 |
| Microsoft.Playwright.MSTest.v4 | 1.65.1 | 1.65.2 |

## Goal (implementer restatement)

Move the 14 outdated central package pins in `Directory.Packages.props` to the latest stable
versions (Aspire 17.0.1, the Microsoft.AspNetCore / Microsoft.Extensions / System.Security.Cryptography.Pkcs
11.0.x set to 11.0.1, Microsoft.NET.Test.Sdk 18.13.0, Microsoft.Playwright.MSTest.v4 1.65.2), and move any
hard-coded copies of those versions elsewhere in the repo so they agree.

Acceptance:
- All 14 pins are at the target (or a newer stable) version.
- Repo copies agree: the Aspire.Hosting.AppHost pin in the packaged DevTools consumer test, and the
  Microsoft.NETCore.App.Ref pin in the analyzer tests (its comment says to keep it in step with the 11.0.x set).
  Playwright browsers are resolved from the package revision at run time, so no separate browser pin exists.
- `./bin/dev build` passes and the affected test files pass; CI runs the full suite, including Playwright E2E.
- `ganda nuget outdated` reports nothing outdated.

## Requirements

- Every package in the table is at its target version (or newer stable, if one
  shipped since) in `Directory.Packages.props`.
- `ganda nuget outdated` reports 0 outdated packages afterward.
- Build and the full test suite pass, including the Playwright end-to-end tests.

## Checklist

- [x] Bump the 14 versions in `Directory.Packages.props`
- [x] Update any matching pins elsewhere (for example a Playwright browser
      install version in CI or the dev CLI) so they agree with 1.65.2
- [x] `./bin/dev build` passes
- [ ] `./bin/dev test` passes (CI runs the full suite; the two touched Fixie suites and E2E passed locally)
- [x] `ganda nuget outdated` shows nothing outdated

## Results

All 14 outdated central package pins move to their latest stable versions: Aspire.Hosting, Aspire.Hosting.AppHost,
and Aspire.Hosting.Dotnet to 17.0.1; the Microsoft.AspNetCore.* / Microsoft.Extensions.* /
System.Security.Cryptography.Pkcs 11.0.0 set to 11.0.1; Microsoft.NET.Test.Sdk to 18.13.0; and
Microsoft.Playwright.MSTest.v4 to 1.65.2. Two hard-coded copies move with them: the Aspire.Hosting.AppHost pin in the
generated consumer project of `packaged-devtools-app-tests.cs`, and the Microsoft.NETCore.App.Ref reference pack in
`analyzer-test-factory.cs` (11.0.1, kept in step with the 11.0.x set as its comment asks; the stale "re-pin at GA"
note is gone). Playwright has no separate browser pin: `scripts/e2e-build.cs` reads the Chromium revision from the
package at run time. The beta.22 release notes list the bumps and the consumer dependency floors that rise
(TimeWarp.State.Blazor, TimeWarp.State.DevTools.Wasm, TimeWarp.State.DevTools.Hosting). All are patch-level servicing
releases except the Microsoft.NET.Test.Sdk minor, which is test-only.

Gates:

- `./bin/dev build` — passed, 0 warnings, 0 errors.
- The edited test files are not standalone runfiles (they live in Fixie test projects), so `./bin/dev test <file>`
  does not apply. Their projects ran the way `scripts/test.cs` runs them
  (`NUGET_PACKAGES=artifacts/nuget-packages`, `dotnet build` then `dotnet tool run fixie <project>`):
  - `tests/timewarp-state-analyzer-tests/analyzer-test-factory.cs` (timewarp-state-analyzer-tests) — 93 passed.
  - `tests/timewarp-state-devtools-tests/packaged-devtools-app-tests.cs` (timewarp-state-devtools-tests) — 124 passed,
    including `PackagedDevToolsApp_Should.StartFromAnOutOfTreeAppHost`.
- `./bin/dev e2e` (Playwright 1.65.2) — passed, 12/12; Chromium revision 1255 was already cached.
- `./bin/dev deps check` — not available in this repo's dev CLI ("Unknown command").
- `ganda nuget outdated` — "All packages are up to date!" (Blazored.LocalStorage / SessionStorage still print
  "not found on nuget.org", out of scope per the task notes).
- The full `./bin/dev test` is left to CI.

### How to validate

Smoke:

1. `./bin/dev build`
2. `ganda nuget outdated`
3. `./bin/dev test` (CI) and `./bin/dev e2e`

Expect:

1. Build succeeds with 0 warnings and 0 errors.
2. "All packages are up to date!"; `Directory.Packages.props` shows Aspire 17.0.1, the Microsoft 11.0.x set at 11.0.1,
   Microsoft.NET.Test.Sdk 18.13.0, and Microsoft.Playwright.MSTest.v4 1.65.2.
3. All suites pass, including the analyzer tests against Microsoft.NETCore.App.Ref 11.0.1, the packaged DevTools
   AppHost test with Aspire.Hosting.AppHost 17.0.1, and the 12 Playwright end-to-end tests.

### Review

Round 1, effort 1, roster general. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean. No misread between the implementer restatement and the task. Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 93ad4548-013a-4c64-9c90-20b504388d44 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 35ae636f-e127-4479-b06e-defc220f6efa, max-turns 500, Done — 2026-12-09T13:44:36Z
- Review oracle: reviewed by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a25b0c-8ffe-7583-bff0-4d3cc084b9de, max-turns 80, clean — 2026-12-09
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b0c-8ffe-7583-bff0-4d3cc084b9de, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-09T13:48:32Z

## Review

- Round 1: Done

## Notes

Five of these are referenced by shipped libraries without `PrivateAssets=all`,
so the bump changes the dependency floor consumers get:

- `Aspire.Hosting`, `Aspire.Hosting.Dotnet` (`source/timewarp-state-devtools-hosting`)
- `Microsoft.AspNetCore.Components.Web` (`source/timewarp-state-blazor`)
- `Microsoft.AspNetCore.Components.WebAssembly` (`source/timewarp-state-devtools-wasm`)

All are patch-level servicing releases.

Not in scope: the same run printed `Blazored.LocalStorage` (4.5.0) and
`Blazored.SessionStorage` (2.4.0) as "not found on nuget.org". They were not
listed as outdated and are left alone here.
