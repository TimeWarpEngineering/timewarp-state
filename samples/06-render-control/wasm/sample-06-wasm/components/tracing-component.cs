#region Purpose
// Records each successful ShouldRender so a later pass cannot hide the category.
#endregion

#region Design
// The line is appended inside ShouldRender, before the render reads the list. OnAfterRender is too late:
// the markup for this pass is already built, and the base method clears RenderReasonRenderReasonCategory there.
// CaptureRenderCaller records GetFrame(1). An override is that frame, so this type takes its own frame
// first and only when the flag is on. The column shows that frame, not ShouldRenderWasCalledBy.
// A skipped pass does not append, and the markup does not update. That silence is the skip.
// The cap keeps a long burst from growing the list without bound. The render count is the full total.
#endregion

namespace Sample06Wasm.Components;

public class TracingComponent : TimeWarpStateComponent
{
  private readonly List<string> TraceList = [];

  [Inject] private TimeWarpStateOptions OptionsTimeWarpStateOptions { get; set; } = null!;

  protected IReadOnlyList<string> Trace => TraceList;

  protected string? RecordedCaller { get; private set; }

  protected override bool ShouldRender()
  {
    if (OptionsTimeWarpStateOptions.CaptureRenderCaller)
    {
      RecordedCaller = DescribeCaller(new StackTrace().GetFrame(1));
    }

    bool shouldRender = base.ShouldRender();
    if (!shouldRender)
    {
      return false;
    }

    string detail = string.IsNullOrEmpty(RenderReasonDetail) ? "" : $" ({RenderReasonDetail})";
    string caller = RecordedCaller is null ? "" : $" via {RecordedCaller}";
    TraceList.Add($"{RenderReasonRenderReasonCategory}{detail}{caller}");
    while (TraceList.Count > 40)
    {
      TraceList.RemoveAt(0);
    }

    return true;
  }

  private static string DescribeCaller(StackFrame? stackFrame)
  {
    MethodBase? methodBase = stackFrame?.GetMethod();
    string className = methodBase?.DeclaringType?.Name ?? "Unknown";
    string methodName = methodBase?.Name ?? "Unknown";
    return $"{className}.{methodName}";
  }
}
