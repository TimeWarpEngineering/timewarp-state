#region Purpose
// Clears the displayed log and the pause buffer.
#endregion

#region Design
// Clear on InspectorLog raises Changed so other circuits refresh; this handler also bumps Revision so
// this circuit re-renders the empty snapshot. Selection and the store pin are dropped with the rows,
// so the State panel follows the default store again.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class ClearLogActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, InspectorLog inspectorLog) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        inspectorLog.Clear(raiseChanged: true);
        InspectorState.SelectedSequence = 0;
        InspectorState.SelectedStoreId = null;
        InspectorState.Revision++;
        return default;
      }
    }
  }
}
