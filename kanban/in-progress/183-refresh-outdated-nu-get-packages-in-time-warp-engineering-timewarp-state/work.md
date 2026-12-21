# Work — task 183

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-state (filter TimeWarp*).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only).
- TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13 (library).
- TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13 (dev-only).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (dev-only, tools/dev-cli).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build; commit the bump; for each new diagnostic id run `ganda repo fix <ID> --dry-run`, apply shipped code fixes, hand-fix the rest (never name an id whose fix deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 12.0.0-beta.24 to 12.0.0-beta.25.
