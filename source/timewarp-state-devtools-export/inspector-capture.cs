#region Purpose
// Defines the TimeWarp.State span names and values shared with the DevTools viewer.
#endregion

#region Design
// timewarp.state.runtime is stamped by the exporter (server or wasm), not by telemetry, so a store
// that exists on both sides of one page stays distinguishable. The store Guid remains the instance id.
// The viewer uses StateFullNameTagName for identity and StateTypeTagName for display.
// SnapshotReasonTagName takes one of the four Snapshot* reason values when capture skips an event.
// Renaming a wire value bumps IngestSchema.CurrentVersion. The public contract is the TimeWarp.State.DevTools.Export
// package. TimeWarp.State.DevTools.Wasm (DEVTOOLS_WASM) and TimeWarp.State.Telemetry (INSPECTOR_CAPTURE_INTERNAL)
// compile this same file as an internal type; there is no second set of constants.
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

  public const string CancelledTagName = "timewarp.state.cancelled";

  public const string StateTypeTagName = "timewarp.state.state_type";

  public const string StateFullNameTagName = "timewarp.state.state_full_name";

  public const string SnapshotReasonTagName = "timewarp.state.snapshot_reason";

  public const string SnapshotOptionOff = "option_off";

  public const string SnapshotNoTypeInfo = "no_type_info";

  public const string SnapshotSerializationFailed = "serialization_failed";

  public const string SnapshotUnchanged = "unchanged";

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
}
