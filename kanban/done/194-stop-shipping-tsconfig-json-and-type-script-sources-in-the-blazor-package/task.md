# Stop shipping `tsconfig.json` and TypeScript sources in the Blazor package

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-blazor-01:** The package gives every consumer its own `tsconfig.json`.
- [x] **RR-blazor-14:** Do not ship TypeScript sources and declarations as web assets.

## What to do

- Set `Pack="false"` on the content item, and delete the target that tried to remove the file.
- Move the TypeScript sources out of `wwwroot`, turn off `declaration`, and delete `wwwroot/types`.

**Done when:** a packed `TimeWarp.State.Blazor` holds no `contentFiles/` entry and no `.ts` file.

## Findings

### RR-blazor-01

- **Where:** `blazor/timewarp-state-blazor.csproj:57-61`
- **Final wording:** The removal target hangs on a target name that TypeScript 7.0.1 no longer has. The published beta.26 package contains the file. Fix: `Pack="false"` on the content item.
- **Fix:** replace the target with one evaluation-time item, `<Content Update="tsconfig.json" Pack="false" />`. Then drop the workaround in `timewarp-architecture`.

### RR-blazor-14

- **Where:** `blazor/tsconfig.json:5-6`; `blazor/wwwroot/types/`; `blazor/wwwroot/typescript/`
- **Final wording:** Nothing imports the two folders, and one declaration file imports a path that does not exist. Fix: move the sources out of `wwwroot` and stop emitting declarations.
- **Fix:** move the sources out of `wwwroot`, turn `declaration` off, and delete `wwwroot/types`. If declarations are wanted, ship one that resolves.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T5 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The code is finished. Only the evidence gate stopped the walk. The readme line of `evidence/timewarp-state.png` ends with a `covers` clause, but the gate accepts the clause only when EVERY name in it is a file (or route) this change adds or modifies. The clause also names declaration files that the change deletes, so the whole clause counts for nothing.
Rewrite the clause so that it names only the files the gate reports as missing: `covers TimeWarp.State.Blazor.lib.module.ts, constants.ts, dot-net-reference.d.ts, logger.ts`. Leave out every deleted file. The rule is in the walk's own evidence instructions: one line per screenshot, the names after the last `covers`. If the gate still refuses these names, write them the way its message names the pictures (`time-warp-state-blazor-lib-module`, `constants`, `dot-net-reference-d`, `logger`). Do not make copies of the screenshot. Remove the `## Blocked` section, commit, and go on.
```
