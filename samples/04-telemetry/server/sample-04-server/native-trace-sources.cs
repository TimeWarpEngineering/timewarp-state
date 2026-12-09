#region Purpose
// Names of the ActivitySources the .NET 11 shared framework emits for this host.
#endregion

#region Design
// Subscribing with AddSource is the whole of the framework trace setup. OpenTelemetry.Instrumentation.AspNetCore
// enriches the same HttpRequestIn activity. On .NET 11 the framework sets the semantic tags, and the package
// skips its own when it detects them (AspNetCoreHasNativeOpenTelemetryTags), so the package adds a dependency
// and no spans. WebAssembly uses Microsoft.AspNetCore.Components in the browser. This server process does not
// see those activities. Circuit and SignalR sources are server-only. The names match the framework constants
// in .NET 11 RC3 (Hosting Application Diagnostics, ComponentsActivitySource, CircuitActivitySource,
// SignalRServerActivitySource).

// Blazor component spans. A click is named Event {attribute} -> {component}.{handler}. The WebAssembly host uses this same source.
#endregion

namespace Sample04Server;

internal static class NativeTraceSources
{
  internal const string AspNetCore = "Microsoft.AspNetCore";

  internal const string Components = "Microsoft.AspNetCore.Components";

  internal const string Circuits = "Microsoft.AspNetCore.Components.Server.Circuits";

  internal const string SignalRServer = "Microsoft.AspNetCore.SignalR.Server";
}
