#region Purpose
// Scoped render-kind record that Blazor components fill from RendererInfo.
#endregion

#region Design
// One instance per DI scope, which is one Store. Prerender and the interactive circuit are
// different scopes, so each store gets its own kind. First Observe wins.
#endregion

namespace TimeWarp.State;

public sealed class StateRenderKind : IStateRenderKind
{
  public string? Name { get; private set; }

  public void Observe(bool isInteractive)
  {
    Name ??= isInteractive ? StateRenderKinds.Interactive : StateRenderKinds.Prerender;
  }
}
