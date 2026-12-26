# RR-consumers-01 by grok-4.7 (reviewer-grok)

RR-consumers-01 Revise
The tutorials are wrong and the samples beside them are right, so this is documentation drift: an Opportunity whose fix edits the documents. It is not a Violation.

Corrected claim: Opportunity. Following the pasted steps in any of the five tutorials does not produce a program that builds and runs against this tree. Trigger (produced): a reader follows those steps. `samples/03-routing/wasm/ai.prompt.md` tells an agent to implement the WebAssembly tutorial, then the routing overview.

`TimeWarp.Mediator.ActionHandler<T>.Handle` returns `ValueTask` in 15.0.0-beta.13 and in beta.4. Every sample handler returns `ValueTask`. The pasted `override Task Handle` at 00 auto `overview.md:308`, 00 server `:198`, 00 wasm `:178`, and 02 `:139` and `:169` does not compile against that base. 00 auto (`:46-48`) and 00 server (`:57-59`) call `AddTimeWarpStateBlazor()` without installing `TimeWarp.State.Blazor`. `dotnet add package TimeWarp.State` has no `--prerelease`; nuget.org's latest stable is 11.0.3, not 12.0.0-beta.26. All three 00 tutorials ask for the .NET 10 SDK while `Directory.Build.props:16` targets `net11.0`, and they name Mediator 15.0.0-beta.2 while `Directory.Packages.props:13` pins beta.13. No tutorial passes `--prerelease` for Mediator; nuget.org's latest stable is 14.0.0.

Tutorial 03 (`:77-111`) replaces `Program.cs` and drops `AddGeneratedMediator`, `AddTimeWarpStateBlazor`, and `AddTimeWarpStateRouting`, which `sample-03-wasm/program.cs:28-33` has. `TwBreadcrumb` calls `GetState<RouteState>()` on first render, and that constructor needs `RouteStackLocationReconciler`, registered only by `AddTimeWarpStateRouting`. The host can start; the first layout render cannot construct `RouteState`. The debug snippet (`:211-219`) does not compile: `IState<T>` exists at `i-state.cs:29` and has no `Value`, nothing registers `IState<RouteState>`, `RouteState` has no `CurrentRoute`, and `RouteStack` is private (`route-state.cs:21`). Lines 38 and 57 link `xref:TimeWarp.State:00-StateActionHandler.md`, the Auto article, then create a standalone `blazorwasm` project. The agent prompt points at the WebAssembly article instead. Tutorial 02 (`:340-341`) does compile: `GetType().Name.Replace("Action", "")` is empty because the nested class is named `Action`. That is a blank label, not a startup failure.

Impact and the include-from-sample remedy stand. The samples are the valid code.


Status: complete
