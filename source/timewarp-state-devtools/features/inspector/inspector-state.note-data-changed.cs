#region Purpose
// Bumps InspectorState.Revision after InspectorLog or InspectorManifest changes.
#endregion

#region Design
// The circuit dispatches this. It does not read or write InspectorLog or InspectorManifest, so it cannot append a
// span or store a manifest.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class NoteDataChangedActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        InspectorState.Revision++;
        return default;
      }
    }
  }
}
