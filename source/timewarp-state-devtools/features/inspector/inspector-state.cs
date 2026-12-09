#region Purpose
// DevTools UI state: filter, selection, pause, and a revision the circuit re-renders on.
#endregion

#region Design
// The span list is InspectorLog, not a property here. A list on this state would be cloned by the
// DevTools compilation only, which is correct, but the HTTP ingest scope cannot see a scoped store.
// Revision bumps when the mailbox changes so subscribers re-render and read Snapshot. Filter,
// selection, the pinned store, pause, tabs, theme, and node expansion are ordinary actions. They are InspectorState,
// so InspectorCapture drops them if they are ever exported.
// ExpandedNodes records an explicit open or closed choice. A path with no entry is open only at the
// root (no '.' and no '['), so new rows do not collapse a tree the user has already opened.
// Diff branches use their own keys (DiffKey) and default open, so every changed path is visible;
// the tree and the diff no longer share a choice.

// Increments when the displayed log should be read again.
// Selected ActionLogEntry.Sequence, or 0 when nothing is selected.
// Pinned store id for the State panel. Null follows the default store (StoreSelection.Default).
// Empty pins the untagged bucket.
// True when ingest is parking spans instead of showing them.
// True when path is expanded. Roots start open; every other path starts closed
// until ExpandedNodes records a choice.
// True when the diff node at path is expanded. Diff branches start open until
// ExpandedNodes records a choice under DiffKey.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public sealed partial class InspectorState : State<InspectorState>
{
  public int Revision { get; private set; }

  public string Filter { get; private set; } = "";

  public long SelectedSequence { get; private set; }

  public string? SelectedStoreId { get; private set; }

  public bool Paused { get; private set; }

  public string DetailTab { get; private set; } = DetailTabState;

  public string JsonView { get; private set; } = JsonViewTree;

  public string Theme { get; private set; } = ThemeSystem;

  public ImmutableDictionary<string, bool> ExpandedNodes { get; private set; } =
    ImmutableDictionary<string, bool>.Empty;

  public const string DetailTabAction = "action";

  public const string DetailTabState = "state";

  public const string DetailTabDiff = "diff";

  public const string DetailTabManifest = "manifest";

  public const string JsonViewTree = "tree";

  public const string JsonViewRaw = "raw";

  public const string ThemeSystem = "system";

  public const string ThemeDark = "dark";

  public const string ThemeLight = "light";

  public bool IsNodeExpanded(string path)
  {
    if (ExpandedNodes.TryGetValue(path, out bool expanded))
    {
      return expanded;
    }

    return path.IndexOf('.', StringComparison.Ordinal) < 0
      && path.IndexOf('[', StringComparison.Ordinal) < 0;
  }

  public static string DiffKey(string path) => "diff:" + path;

  public bool IsDiffNodeExpanded(string path) =>
    !ExpandedNodes.TryGetValue(DiffKey(path), out bool expanded) || expanded;

  public override void Initialize()
  {
    Revision = 0;
    Filter = "";
    SelectedSequence = 0;
    SelectedStoreId = null;
    Paused = false;
    DetailTab = DetailTabState;
    JsonView = JsonViewTree;
    Theme = ThemeSystem;
    ExpandedNodes = ImmutableDictionary<string, bool>.Empty;
  }
}
