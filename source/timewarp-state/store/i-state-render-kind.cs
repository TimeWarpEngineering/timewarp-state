#region Purpose
// Optional per-scope render kind a host records so telemetry can tag spans.
#endregion

#region Design
// The store Guid already distinguishes two pipelines. This name is only the host's label
// (prerender or interactive) when the host can tell. Telemetry reads Name at emit time.
// Observe is first-write-wins so one scope keeps the kind it was created under.
// A host that cannot tell leaves the service unregistered; spans then carry the store id alone.

// Static server render. The store is thrown away when the response completes.
// Records the render kind. The first call wins.
// True when the renderer is interactive.
#endregion

namespace TimeWarp.State;

public static class StateRenderKinds
{
  public const string Prerender = "prerender";

  public const string Interactive = "interactive";
}

public interface IStateRenderKind
{
  string? Name { get; }

  void Observe(bool isInteractive);
}
