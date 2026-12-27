#region Purpose
// Marks an action that does not count as user activity for timers.
#endregion

#region Design
// Unlike an internal action, a timer-driven action still participates in normal action tracking.
#endregion

namespace TimeWarp.State.Plus.Features.Timers;

public interface INonActivityAction : IAction;
