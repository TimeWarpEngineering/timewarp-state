#region Purpose
// Imports for the browser sample and its optional generated pipeline.
#endregion

#region Design
// The baseline omits Mediator and the State project.
#endregion

global using System.Runtime.InteropServices.JavaScript;
global using NetWasm.UI;
global using NetWasm.UI.Browser;
global using NetWasm.UI.Reactive;
#if !BASELINE
global using Microsoft.Extensions.DependencyInjection;
global using TimeWarp.Features.StateTransactions;
global using TimeWarp.Mediator;
global using TimeWarp.State;
global using TimeWarp.Mediator.Generated;
#endif
