#region Purpose
// Opt-in marker that puts one ActionSet's Action into the generated per-assembly action catalog.
#endregion

#region Design
// Lives in the runtime package so consumers apply it from TimeWarp.State; the source generator and
// analyzer resolve it by metadata name (TimeWarp.State.CatalogActionAttribute).
// Only valid on the nested Action class of a *ActionSet (TWS0004). Description is required and is one
// plain sentence (TWS0005). Name defaults to <StateWithoutSuffix>.<ActionSetWithoutSuffix> and must be
// unique per assembly (TWS0006). DisplayName is optional authored UI copy; when given it must not be
// empty or whitespace (TWS0008). It is never derived here: consumers choose their own fallback.
// Permissions are opaque ids owned by the consumer; TimeWarp.State never enforces them.
// Unrelated to [TrackAction], which only drives the busy indicator.

// Opts an action into the generated action catalog so hosts can enumerate and execute it at runtime
// (for example a command palette or agent tools).
// Apply to the nested Action class of an *ActionSet. Actions without this attribute are never cataloged.
// Catalog name. Defaults to <StateWithoutSuffix>.<ActionSetWithoutSuffix>,
// for example Credentials.AddPasskey.
// Human-facing label for UIs such as command palettes and menus, for example Link Microsoft 365.
// Optional; when set it must not be empty or whitespace.
// Name stays the stable identifier. TimeWarp.State does not derive a label when this is not set;
// consumers decide how to fall back.
// Who the action is offered to. Defaults to ActionVisibility.Human.
#endregion

namespace TimeWarp.State;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class CatalogActionAttribute : Attribute
{
  public string Description { get; set; } = string.Empty;

  public string? Name { get; set; }

  public string? DisplayName { get; set; }

  public string[] Permissions { get; set; } = [];

  [TypeStemIdentifier("Shipped authoring and catalog name; ActionVisibility already names the role.")]
  public ActionVisibility Visibility { get; set; } = ActionVisibility.Human;
}
