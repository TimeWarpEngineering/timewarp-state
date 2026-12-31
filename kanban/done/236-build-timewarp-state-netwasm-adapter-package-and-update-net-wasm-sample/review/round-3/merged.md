# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: b2d606923b73d607141671a8e2690a53cc9ddad4..4d573fbf0a5472ed2c73b18ee403fd3e081a1206
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/timewarp-state-netwasm.csproj:8

Violation. The new package joined the derived pack set without an allow-list entry or layout, which broke dev test and dev pack. Fixed in round 2 and unchanged since: IsPackable is false, and the readme documents the explicit pack and publish commands.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:30

Violation. Selectors stayed stale after Store.Reset or RemoveState. Fixed in round 2 and unchanged since: the refresh callback reads store.GetState<TState>(), which recreates a removed state, and smoke.mjs covers Reset.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:46

Opportunity. A failing binding could replace the action's own outcome. Fixed: Reconcile still catches the exception, so the handler result, exception or cancellation is preserved. The M6 change only affects where the error is reported.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/236-build-timewarp-state-netwasm-adapter-package-and-update-net-wasm-sample/work.md

Opportunity. The recorded results did not cover the change. Fixed: work.md records the affected suite, both pack routes and the browser runs. It was updated again for the M6 fix with a new smoke run and new publish sizes.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: samples/netwasm/program.cs:122

Opportunity. The page headings described two signal strategies that no longer exist. Fixed: the headings read Whole-state selector and Property selectors, and the screenshot shows them.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-netwasm/state-signals.cs:48

Opportunity. Binding errors disappeared when no logger was registered, which is the readme and sample setup. Fixed: Reconcile now sends the exception to globalThis.console.error through a JSImport when logger is null, and keeps LogError otherwise. The readme says where the error goes and that a binding that threw stays stale until its component is rebuilt. The diagnostics step in smoke.mjs requires a console error containing Diagnostic binding failure.

## Evidence

- program.png

## Reviewer summary

Round 3 is clean: M6 is fixed, M1 to M5 stay fixed, and I found nothing new.

When no logger is registered, a failing binding now writes its exception to the browser's console.error. With a logger registered it still goes to LogError. In both cases the action keeps its own result. The adapter readme says where the error goes and that a binding that threw stays stale until its component is rebuilt. The diagnostics smoke step now fails unless the console error appears.

I did not run a build, tests, an audit or the smoke script. I relied on the implementer's record, which reports both Release publishes and the State and diagnostics browser runs passing after the fix. I compared that record with the published output still on disk: the new import is present in the State and diagnostics builds, and the State Probe.wasm is 660992 bytes, matching the size table.

The fallback calls console.error through a JavaScript import because the repo bans System.Console (RS0030). I do not count that as dodging the rule: the rule steers terminal output to ITerminal, this code runs only in a browser, and work.md states the reason.

Two things remain for later. The full dev test suite was left to CI, so CI still has to confirm it. The branch was 4 commits behind master when I checked, without a fetch.

The goal restatement matches the task, so there is no misread to record. I added the round 3 session line and the clean disposition to work.md and left them unstaged.
