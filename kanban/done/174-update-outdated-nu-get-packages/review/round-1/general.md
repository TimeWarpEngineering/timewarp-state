# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/174-update-outdated-nu-get-packages` vs `master`

## Summary

The change moves all 14 central pins in `Directory.Packages.props` to the versions in the task table: Aspire.Hosting, Aspire.Hosting.AppHost, and Aspire.Hosting.Dotnet to 17.0.1; the Microsoft.AspNetCore, Microsoft.Extensions, and System.Security.Cryptography.Pkcs set to 11.0.1; Microsoft.NET.Test.Sdk to 18.13.0; Microsoft.Playwright.MSTest.v4 to 1.65.2. The two hard-coded copies move with them: Aspire.Hosting.AppHost 17.0.1 in the generated consumer project in `packaged-devtools-app-tests.cs`, and Microsoft.NETCore.App.Ref 11.0.1 in `analyzer-test-factory.cs`. No other live `Version="11.0.0"`, `17.0.0`, `18.12.0`, or `1.65.1` pin remains in project, props, or workflow files. Playwright has no separate browser pin: `scripts/e2e-build.cs` reads the Chromium revision from the package `browsers.json`, and `ci-command.cs` reads the Playwright package version from `Directory.Packages.props`.

The implementer restatement matches the task. It names the same 14 targets, and the extra acceptance lines (the AppHost copy, the reference-pack pin, and runtime browser resolution) are the checklist item "update any matching pins elsewhere" applied to the copies that exist. The requirements still ask for a full test suite; the restatement leaves that suite to CI, and the checklist item stays unchecked. `## Results` records `./bin/dev build` (0 warnings, 0 errors), the two touched Fixie projects (analyzer 93 passed, devtools 124 passed), `./bin/dev e2e` (12/12 on Playwright 1.65.2), and `ganda nuget outdated` ("All packages are up to date!"). That record covers this pin change. The full suite stays with CI, as the review ground rules require. No gates were re-run.

Shipped floors that rise are the public package references: TimeWarp.State.Blazor and TimeWarp.State.Plus on Microsoft.AspNetCore.Components.Web, TimeWarp.State.DevTools.Wasm on Microsoft.AspNetCore.Components.WebAssembly, and TimeWarp.State.DevTools.Hosting on Aspire.Hosting and Aspire.Hosting.Dotnet. The new beta.22 notes name Blazor, Wasm, and Hosting. They do not name Plus. That follows the task Notes, which list the same consumers and also omit Plus, and the sentence that is written is true. The Plus nuspec already allow-lists Components.Web, so the central pin moves its floor without a further edit. Not raised.

## Issues

None.
