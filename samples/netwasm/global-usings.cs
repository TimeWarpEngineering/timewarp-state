#region Purpose
// Imports for the browser sample and its optional generated pipeline.
#endregion

#region Design
// The baseline omits Mediator and the linked State sources.
#endregion

global using System.Runtime.InteropServices.JavaScript;
global using NetWasm.UI;
global using NetWasm.UI.Browser;
global using NetWasm.UI.Reactive;
#if !BASELINE
global using TimeWarp.Mediator.Generated;
#endif
