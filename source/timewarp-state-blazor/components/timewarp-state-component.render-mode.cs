#region Purpose
// TimeWarpStateComponent's render bookkeeping: RenderCount, IsPreRendering and the per-render diagnostics.
#endregion

#region Design
// OnAfterRender counts and trace-logs each render, then clears the diagnostics so the next cycle's render
// reason starts clean. IsPreRendering is derived from RendererInfo.IsInteractive.
#endregion

namespace TimeWarp.State;

public partial class TimeWarpStateComponent
{
  public int RenderCount { get; private set; }

  protected bool IsPreRendering => !RendererInfo.IsInteractive;
  
  protected override void OnAfterRender(bool firstRender)
  {
    base.OnAfterRender(firstRender);
    RenderCount++;

    Logger.LogTrace
    (
      EventIds.TimeWarpStateComponent_OnAfterRenderEventId, 
      "{ComponentId}: Rendered, {Details} ",
      Id,
      new
      {
        RenderCount,
        RenderReason,
        RenderReasonDetail,
        ShouldRenderWasCalledBy,
        SetParametersAsyncWasCalledBy,
      }
    );
    ResetLifeCycleProperties();
  }

  private void ResetLifeCycleProperties()
  {
    RenderReason = RenderReasonCategory.None;
    RenderReasonDetail = null;
    SetParametersAsyncWasCalledBy = null;
    ShouldRenderWasCalledBy = null;
    StateHasChangedWasCalledBy = null;
  }
}
