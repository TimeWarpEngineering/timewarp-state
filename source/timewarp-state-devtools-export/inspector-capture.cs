#region Purpose
// Decides which TimeWarp.State spans the DevTools channel keeps.
#endregion

#region Design
// Tag names match TimeWarp.State.Telemetry's span tags. InspectorState is the DevTools UI state
// simple name (DeclaringType.Name). Dropping that name, and timewarp.state.inspector=true, stops a
// miswired exporter from feeding the inspector's own actions back into the log it displays.
// timewarp.state.runtime is stamped by the exporter (server or wasm), not by telemetry, so a store
// that exists on both sides of one page stays distinguishable. The store Guid remains the instance id.
// The constants on this type are the span wire contract between the State emitters in this repository and the
// DevTools viewer (TimeWarp.DevTools.State in timewarp-dev-tools): ActivitySourceName, ActionTagName,
// StateTypeTagName, InspectorTagName, SnapshotJsonTagName, SnapshotTruncatedTagName, SnapshotEventName,
// DiffEventName, RemovedEventName, KindTagName, InitKind, LoadKind, StoreTagName, RenderTagName, PrerenderRender, InteractiveRender,
// RuntimeTagName, ServerRuntime, WasmRuntime. Callers use the constants and do not copy the strings. Renaming one
// is a wire break and bumps IngestSchema.CurrentVersion. The public contract is the TimeWarp.State.DevTools.Export
// package. TimeWarp.State.DevTools.Wasm (DEVTOOLS_WASM) and TimeWarp.State.Telemetry (INSPECTOR_CAPTURE_INTERNAL)
// compile this same file as an internal type; there is no second set of constants.

// Span tag: when true, the span is the inspector's own action and is dropped.
// Value of KindTagName for a snapshot emitted when a state is initialized.
// Span tag: PrerenderRender or InteractiveRender when the host can tell.
// Returns false for inspector spans. Other spans are captured, including actions with no enclosing state.
// Value of StateTypeTagName, or null.
// Value of InspectorTagName, or null.
#endregion

namespace TimeWarp.State.DevTools.Export;

#if DEVTOOLS_WASM || INSPECTOR_CAPTURE_INTERNAL
internal static class InspectorCapture
#else
public static class InspectorCapture
#endif
{
  public const string ActivitySourceName = "TimeWarp.State";

  public const string ActionTagName = "timewarp.state.action";

  public const string StateTypeTagName = "timewarp.state.state_type";

  public const string InspectorTagName = "timewarp.state.inspector";

  public const string SnapshotJsonTagName = "snapshot.json";

  public const string SnapshotTruncatedTagName = "snapshot.truncated";

  public const string SnapshotEventName = "state.snapshot";

  public const string DiffEventName = "state.diff";

  public const string RemovedEventName = "state.removed";

  public const string KindTagName = "timewarp.state.kind";

  public const string InitKind = "init";

  public const string LoadKind = "load";

  public const string StoreTagName = "timewarp.state.store";

  public const string RenderTagName = "timewarp.state.render";

  public const string PrerenderRender = "prerender";

  public const string InteractiveRender = "interactive";

  public const string RuntimeTagName = "timewarp.state.runtime";

  public const string ServerRuntime = "server";

  public const string WasmRuntime = "wasm";

  public const string InspectorStateTypeName = "InspectorState";

  public static bool ShouldCapture(string? stateTypeName, string? inspectorTag)
  {
    if (string.Equals(inspectorTag, "true", StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    if (string.Equals(stateTypeName, InspectorStateTypeName, StringComparison.Ordinal))
    {
      return false;
    }

    return true;
  }
}
