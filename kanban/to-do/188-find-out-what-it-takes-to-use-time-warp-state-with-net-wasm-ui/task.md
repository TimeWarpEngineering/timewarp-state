# Find out what it takes to use TimeWarp.State with NetWasm.UI

## Description

[NetWasm.UI](https://github.com/matengo/NetWasm.UI) is a C# UI framework that compiles ahead of time to WebAssembly. It is not Blazor: there is no renderer that compares trees. Components read signals, and only what reads a changed signal updates. It looks promising, and we want to know what it would take to use TimeWarp.State in it.

This is an investigation with a small working sample. It ends in a written answer, not in a shipped package.

The starting point, read on 2026-12-26:

- `timewarp-state` (the core) references only TimeWarp.Mediator and annotations. The Blazor parts are in `timewarp-state-blazor` and `timewarp-state-plus`. A `timewarp-state-netwasm` package beside `timewarp-state-blazor` is therefore the shape to test first.
- **First obstacle: the target framework.** TimeWarp.State and TimeWarp.Mediator target only `net11.0`. NetWasm.UI 0.23 apps target `net10.0-netwasm`, and NuGet offers them `net10.0-netwasm`, `net10.0`, `net9.0`, `net8.0` or .NET Standard assets. As they are, our packages cannot be referenced.
- **Second obstacle: reflection.** Looking up members at run time throws there, and so does Microsoft dependency injection when it has to find a constructor. NetWasm has its own build of that container with generated activation.
- **Different update model.** TimeWarp.State re-renders the components subscribed to a state type (`Subscriptions`, `ITimeWarpStateComponent`). NetWasm.UI wants values read through `Signal<T>` and `Computed<T>`.

## Checklist

- [ ] Say what stops the core and TimeWarp.Mediator from building for `net10.0-netwasm`: C# or library features that need .NET 11, and anything else the build reports.
- [ ] List what the core, the mediator and their generated code do at run time that NetWasm does not support, with the file for each. Run the code in a browser; a successful build does not prove it works.
- [ ] Build a small sample: one state, two actions (one of them async), and two NetWasm.UI components that read different values of that state. Use local builds; do not publish packages.
- [ ] Try at least two ways to connect a state to signals, for example one signal per state type, and a generated signal or computed value per property. Show which components update after an action in each.
- [ ] Check that cloning a state, rolling back after an exception, and the pipeline behaviors still work in the sample.
- [ ] Go through State.Plus, the DevTools and telemetry, and mark each feature as works, needs a port, or not needed because NetWasm.UI has it (routing, for example).
- [ ] Measure the download size of the sample with and without TimeWarp.State.
- [ ] Write the answer in `report/`: what has to change in which repository, how large each piece is, the risks, and one recommendation (go, wait, or no).

Done when: the sample runs in a browser from a documented command, and the report lists the follow-up cards we would file if the answer is go.

## Constraints

- Keep the sample out of the shipped packages and out of the normal build.
- Do not change the public API or the target frameworks of the packages in this task. Say in the report what would have to change.
- Pin the NetWasm.UI and NetWasm.Sdk versions used. NetWasm.UI is at 0.x and its API may still change.
- Record the license terms in the report. NetWasm.UI is MIT. The NetWasm compiler and tools use the NetWasm Community License, which is free only below a company size and revenue limit. That matters for people who use our packages.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

- Steven, 2026-12-25: "We need to create a task in time warp state. To see what it takes to integrate Time Warp State into netwasm.ui." and "this is looking more and more promising".
- Release that prompted it: https://github.com/matengo/NetWasm.UI/releases/tag/v0.23.0
- Useful pages in its `docs/`: `reactivity.md`, `services.md`, `libraries.md`, `compatibility.md`, `testing.md`. A shared state sample is `samples/Counter/AppState.cs`.

## Resume note

2026-12-30

```text
Reference site shared by Steven: https://netui.dev/
```
