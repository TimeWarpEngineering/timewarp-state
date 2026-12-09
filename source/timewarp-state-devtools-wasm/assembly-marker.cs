#region Purpose
// Marker type for the browser DevTools exporter assembly.
#endregion

#region Design
// No MediatorAssembly and no IState. Referencing this package must not register inspector states.
#endregion

namespace TimeWarp.State.DevTools.Wasm;

public sealed class AssemblyMarker;
