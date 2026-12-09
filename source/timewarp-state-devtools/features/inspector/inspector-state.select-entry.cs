#region Purpose
// Selects an action-log row and pins the State panel to that row's store.
#endregion

#region Design
// Sequence 0 means no selection and leaves the store pin alone. A known row also pins its store
// (empty for untagged), so the State panel shows the state after that action. One action, so the
// page never dispatches a selection and a pin as two steps. InspectorLog is read, never written.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class SelectEntryActionSet
  {
    public sealed class Action : IAction
    {
      public Action(long sequence)
      {
        Sequence = sequence;
      }

      public long Sequence { get; }
    }

    public sealed class Handler(IStore store, InspectorLog inspectorLog) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        InspectorState.SelectedSequence = action.Sequence;
        if (inspectorLog.TryGetEntry(action.Sequence, out ActionLogEntry? actionLogEntry) && actionLogEntry is not null)
        {
          InspectorState.SelectedStoreId = actionLogEntry.StoreId;
        }

        return default;
      }
    }
  }
}
