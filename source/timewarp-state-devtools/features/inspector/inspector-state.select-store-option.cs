#region Purpose
// Applies a choice from the State panel's store picker: pin a store, pin untagged, or follow live.
#endregion

#region Design
// One action, so the picker never dispatches a pin and a selection reset as two steps.
// The picker's option values are StoreOptionFollow, StoreOptionUntagged, or a store id. Store ids
// are Guids, so neither marker collides with a real id. A blank value follows live, like the
// original page did for a missing option value. Picking a store clears the selected row, because
// the row may belong to a different store.

// Store picker option that follows the default store.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public const string StoreOptionFollow = "follow:";

  public const string StoreOptionUntagged = "untagged:";

  public static class SelectStoreOptionActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string option)
      {
        Option = option ?? "";
      }

      public string Option { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        InspectorState.SelectedStoreId = action.Option switch
        {
          "" or StoreOptionFollow => null,
          StoreOptionUntagged => "",
          _ => action.Option
        };
        InspectorState.SelectedSequence = 0;
        return default;
      }
    }
  }
}
