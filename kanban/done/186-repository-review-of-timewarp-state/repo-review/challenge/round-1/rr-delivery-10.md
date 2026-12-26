# RR-delivery-10 by grok-4.7 (reviewer-grok)

RR-delivery-10 Uphold
`.config/dotnet-tools.json` lists seven tools. Scripts and the dev CLI invoke only `fixie`: `test-command.cs` and `pack-command.cs` restore the manifest and run `fixie`. `scripts/e2e-dev-certs.cs` calls the SDK command `dotnet dev-certs`, not the manifest command `dotnet-linux-dev-certs`. No workflow, script, or dev endpoint runs `dotnet-outdated`, `cleanup`, `dotnet-dotCover`, `reportgenerator`, or `docfx`. The `docfx` strings in `nuget-package-isolation-tests.cs` are fixture filenames. `documentation/docfx.json` exists, and `workflow.yml` has a single `ci` job. `nuget.config` sets `globalPackagesFolder` to `artifacts/nuget-packages`, so each worktree unpacks the whole manifest. NuGet HEAD sizes match the finding: docfx 2.77.0 is 218.7 MB, JetBrains dotCover 2024.1.4 is 51.0 MB, and fixie.console 3.4.0 is 45 KB. Deleting the five unused tools, and moving or deleting `docfx`, removes that restore cost.

ORACLE_RESULT: Done

Status: complete
