# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: b2d606923b73d607141671a8e2690a53cc9ddad4..4d573fbf0a5472ed2c73b18ee403fd3e081a1206
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-state-netwasm/timewarp-state-netwasm.csproj:8

Violation. The new package joined the derived pack set without an allow-list entry or layout, which broke dev test and dev pack. Fixed in round 2 and unchanged since: IsPackable is false, and the readme documents the explicit pack and publish commands.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-state-netwasm/state-signals.cs:30

Violation. Selectors stayed stale after Store.Reset or RemoveState. Fixed in round 2 and unchanged since: the refresh callback reads store.GetState<TState>(), which recreates a removed state, and smoke.mjs covers Reset.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-netwasm/state-signals.cs:46

Opportunity. A failing binding could replace the action's own outcome. Fixed: Reconcile still catches the exception, so the handler result, exception or cancellation is preserved. The M6 change only affects where the error is reported.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/236-build-timewarp-state-netwasm-adapter-package-and-update-net-wasm-sample/work.md

Opportunity. The recorded results did not cover the change. Fixed: work.md records the affected suite, both pack routes and the browser runs. It was updated again for the M6 fix with a new smoke run and new publish sizes.

### M5 — Severity: nit — Status: fixed

- Location: samples/netwasm/program.cs:122

Opportunity. The page headings described two signal strategies that no longer exist. Fixed: the headings read Whole-state selector and Property selectors, and the screenshot shows them.

### M6 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-netwasm/state-signals.cs:48

Opportunity. Binding errors disappeared when no logger was registered, which is the readme and sample setup. Fixed: Reconcile now sends the exception to globalThis.console.error through a JSImport when logger is null, and keeps LogError otherwise. The readme says where the error goes and that a binding that threw stays stale until its component is rebuilt. The diagnostics step in smoke.mjs requires a console error containing Diagnostic binding failure.

## Reviewer notes

Reviewed the delta from b2d60692 to 4d573fbf: state-signals.cs, the adapter readme, smoke.mjs and the updated work.md record. Also read the rest of the adapter, the sample, the State registration code and the repo's banned-symbol list.

M6 is resolved. The sample and the readme setup register no logger, so they take the new console.error path. The smoke step starts listening for the console message before it clicks, so it cannot miss the error. The action outcome is still preserved.

The JavaScript import adds no new requirement for adapter users, since the adapter already targets NetWasm.UI browser apps. It is used because RS0030 bans System.Console. That rule is about terminal output, and the choice is recorded in work.md, so it is not a silenced check.

The recorded results cover the change. The State Probe.wasm on disk matches the recorded 660992 bytes, and the import appears in both the State and diagnostics output.

The screenshot reads correctly as a page: the title and headings match the content, both views show zero after reset, the status reads Store reset · Probe disposed, and the buttons and cards are laid out cleanly. It predates the M6 fix, which did not change the page. The goal restatement matches the task, so there is no misread.
