#region Purpose
// Unpins the State panel so it follows the default store again.
#endregion

#region Design
// The store selector's Follow live option dispatches this. Null SelectedStoreId means follow
// StoreSelection.Default, the newest store that is not a prerender.

// The follow-default-store action.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class FollowDefaultStoreActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        InspectorState.SelectedStoreId = null;
        return default;
      }
    }
  }
}
