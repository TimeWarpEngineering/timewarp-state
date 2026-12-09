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

## Requirements

- Every package in the table is at its target version (or newer stable, if one
  shipped since) in `Directory.Packages.props`.
- `ganda nuget outdated` reports 0 outdated packages afterward.
- Build and the full test suite pass, including the Playwright end-to-end tests.

## Checklist

- [ ] Bump the 14 versions in `Directory.Packages.props`
- [ ] Update any matching pins elsewhere (for example a Playwright browser
      install version in CI or the dev CLI) so they agree with 1.65.2
- [ ] `./bin/dev build` passes
- [ ] `./bin/dev test` passes
- [ ] `ganda nuget outdated` shows nothing outdated

## Session

- Created: 93ad4548-013a-4c64-9c90-20b504388d44 (2026-12-09)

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
