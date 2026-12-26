# RR-delivery-05 by grok-4.7 (reviewer-grok)

RR-delivery-05 Revise
Corrected claim: Opportunity. Run the Fixie suites against the Release build, and do not build them again. `build-command.cs:104-107` builds the solution filter in Release. `scripts/test.cs:43-122` then builds nine Fixie projects with no configuration and runs `dotnet fixie` with no configuration. No project sets `<Configuration>`, so both steps are Debug. Fixie 3.4.0's help text says the default configuration is Debug and that `--no-build` skips the build. `pack-command.cs:167-183` builds the packaging tests in Release and then runs Fixie with no configuration, so those tests execute a Debug rebuild. Impact: the Fixie suites never run the Release binaries that ship, and a new Fixie project added only to the solution is skipped with no message. The end-to-end publish is already Release (`e2e-build.cs:114-127`). Its `dotnet clean` (`e2e-build.cs:68`) passes no configuration, so it cleans Debug only and does not delete that Release output. Fix: after `dev build`, run `dotnet fixie --configuration Release --no-build` for solution projects that reference Fixie, excluding the packaging project (it needs the nupkg and already runs after pack) and the Playwright project. Delete the nine Debug build steps. Do not drop the end-to-end clean in order to keep the Release build. Taking every solution project except packaging and end-to-end would also run Fixie on the samples and the test app.

ORACLE_RESULT: Done

Status: complete
