#region Purpose
// Base class for ActionSet handlers that need the IStore.
#endregion

#region Design
// Derives from TimeWarp.Mediator.ActionHandler<TAction> so the Mediator generator discovers it. It is named
// StateActionHandler, not ActionHandler, to avoid a CS0104 ambiguity when both namespaces are imported.

// Base handler for a nested ActionSet Handler that needs the IStore.
// Derives from TimeWarp.Mediator.ActionHandler{TAction} (TimeWarp.Mediator) so the
// TimeWarp.Mediator source generator discovers it as the IRequestHandler{TRequest} for
// TAction. The name differs from the contracts base type on purpose: both
// TimeWarp.State and TimeWarp.Mediator are normally imported together, and a second
// ActionHandler<T> would be ambiguous (CS0104).
// The action handled.
#endregion

namespace TimeWarp.State;

public abstract class StateActionHandler<TAction>
(
  IStore store
) : TimeWarp.Mediator.ActionHandler<TAction> where TAction : IAction
{
  protected IStore Store { get; set; } = store;
}
