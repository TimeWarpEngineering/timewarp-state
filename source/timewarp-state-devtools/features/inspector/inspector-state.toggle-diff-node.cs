#region Purpose
// Flips one diff node between open and closed.
#endregion

#region Design
// Diff choices are stored under DiffKey so they never share a choice with the tree. Reads
// IsDiffNodeExpanded inside the handler so the diff's click only dispatches the path.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class ToggleDiffNodeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string path)
      {
        Path = path ?? "";
      }

      public string Path { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (action.Path.Length == 0)
        {
          return default;
        }

        bool expanded = InspectorState.IsDiffNodeExpanded(action.Path);
        InspectorState.ExpandedNodes = InspectorState.ExpandedNodes.SetItem(DiffKey(action.Path), !expanded);
        return default;
      }
    }
  }
}
