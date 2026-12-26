# Proposed architecture

- Written by: claude-opus-5-6 / fd774a28-adcf-4f9f-84c5-42af7e5bbb94, 2026-12-27
- Compare with: `architecture.md` (observed and intended). T numbers refer to `recommendations.md`.

The direction of the dependencies stays as it is. The review found no cycle, no leaked dependency and no forbidden edge. The proposal removes four projects, moves some types to the package that uses them, and gives each
state one owner in the store.

## Packages: proposed

Solid arrows are references that reach the consumer. Dotted arrows are build-time only. The analyzers and the generator inside `TimeWarp.State` keep their edges and are not drawn.

```mermaid
flowchart TD
  subgraph shipped[Packages]
    State[TimeWarp.State]
    Blazor[TimeWarp.State.Blazor]
    Plus[TimeWarp.State.Plus]
    Telemetry[TimeWarp.State.Telemetry]
    Export[DevTools.Export]
    Wasm[DevTools.Wasm]
  end
  Mediator[[TimeWarp.Mediator]]
  Viewer[[TimeWarp.DevTools.State, in timewarp-dev-tools]]

  State --> Mediator
  Blazor --> State
  Plus --> State
  Plus --> Blazor
  Telemetry --> State
  Telemetry --> Mediator
  Export --> State
  Telemetry -.links 1 file.-> Export
  Wasm -.links 5 files.-> Export
  Viewer --> Export
```

| Change | Task | Findings |
|--------|------|----------|
| The Hosting and App packages and the viewer project go. The viewer in `timewarp-dev-tools` is the only one | T6 | RR-channel-10 |
| The Policies package goes, and its useful rules become analyzers. This waits for Q2 | T35 | RR-plus-16 |
| The persistence types move from core to Plus. This waits for Q2 | T36 | RR-x-08 |
| `Subscriptions`, `ITimeWarpStateComponent` and their event ids move from core to Blazor. Core no longer opens its internals to Blazor | T36 | RR-x-08 |
| Wasm links one more file from Export, which holds the endpoint names and URL rules | T16 | RR-channel-11 |

If the answer to Q2 is no, Policies stays with its one reference to core, and the persistence types stay in core.

## State lifetime: proposed

Today four dictionaries in the store share one key, and rollback, telemetry and saving can each create a state by asking for it. A load from storage tells nobody that the state changed.

```mermaid
flowchart TD
  Entry[Store entry, one per state: instance, lock, token, initialization task]
  Action[Running action]
  Rollback[Rollback]
  Save[Save to browser storage]
  Snapshot[Telemetry snapshot]
  Load[Load from browser storage]
  Loaded[State loaded notification, declared in core]
  Render[Blazor subscribers]

  Entry -->|gives its token to| Action
  Rollback -->|replace only if still current| Entry
  Save -->|find, never create| Entry
  Snapshot -->|find, never create| Entry
  Load -->|sets the state| Entry
  Load -->|outcome, a closed enum| Save
  Load -->|after success| Loaded
  Loaded --> Render
  Loaded --> Snapshot
```

- **Removal** cancels the entry's token and disposes its instance. Running actions stop, and nothing brings the state back (T8, T10).
- **The outcome** tells the save whether storage was available and readable (T9).
- **The notification** belongs in core, because Blazor and Telemetry do not reference Plus (T11).

## Rules

C numbers are the rules in `architecture.md`.

| Rule | Change | Check | Task |
|------|--------|-------|------|
| C2, allowed package dependencies | Remove the rows of the deleted packages | Existing | T6, T35 |
| C5 and the inspector half of C6 | They end with the viewer project. Keep the check that Export holds no `IState` types | Existing | T6 |
| C12, Plus follows the policies | The analyzers enforce the rules that are kept | Proposed: analyzer tests with failing examples | T35 |
| C13, the span contract | Unchanged. The three additions of T17 raise the version at most once | Partial, as today | T17 |
| New: work after `next` in a host behavior must not throw | Written in the Design region of `source/timewarp-state/assembly-marker.cs` | Proposed: tests with a throwing storage service and a throwing subscriber | T9 |
| New: no state type is registered as scoped | Every state is transient in the container, and the store owns the live one | Proposed: a registration test | T7 |
| New: a package contains only the files it lists | An allowed list per package | Proposed: the package test | T40 |

C1, C3, C4 and C7 to C11 stay as they are. For the evidence gaps, T6 answers G3. G1 and G2 stay open, and no task depends on them.

Status: complete
