#region Purpose
// Runtime descriptor of one [CatalogAction] action, emitted by the source generator.
#endregion

#region Design
// Execute is a generated static lambda that resolves the state from the store and calls the same
// generated State.Method(...) the ActionSet method generator emits: no reflection, AOT and trim safe.
// Arguments are positional in constructor order; trailing optional arguments may be omitted.
// DisplayName is copied from the attribute literal and stays null when not set; no fallback is synthesized.

// Human-facing label for command palettes and menus, from CatalogActionAttribute.DisplayName.
// Null when not set; Name stays the stable identifier and consumers choose the fallback.
// JSON schema object describing Parameters. Complex parameter types carry their CLR type name only.
// Sends the action through the store's state. Does not check Permissions.
// Store that resolves the owning state.
// Positional arguments in constructor order; trailing optional arguments may be omitted.
// Cancels the send.
#endregion

namespace TimeWarp.State;

public sealed class ActionCatalogEntry
{
  private readonly Func<IStore, object?[], CancellationToken, Task> Executor;

  public ActionCatalogEntry
  (
    string name,
    string description,
    IReadOnlyList<string> permissions,
    [TypeStemIdentifier("Generated code passes this named argument; it matches the Visibility property.")] ActionVisibility visibility,
    Type stateType,
    Type actionType,
    IReadOnlyList<ActionCatalogParameter> parameters,
    string inputSchema,
    Func<IStore, object?[], CancellationToken, Task> executor,
    string? displayName = null
  )
  {
    Name = name;
    Description = description;
    Permissions = permissions;
    Visibility = visibility;
    StateType = stateType;
    ActionType = actionType;
    Parameters = parameters;
    InputSchema = inputSchema;
    Executor = executor;
    DisplayName = displayName;
  }

  public string Name { get; }

  public string? DisplayName { get; }

  public string Description { get; }

  public IReadOnlyList<string> Permissions { get; }

  [TypeStemIdentifier("Shipped authoring and catalog name; ActionVisibility already names the role.")]
  public ActionVisibility Visibility { get; }

  public Type StateType { get; }

  public Type ActionType { get; }

  public IReadOnlyList<ActionCatalogParameter> Parameters { get; }

  public string InputSchema { get; }

  public Task Execute(IStore store, object?[]? arguments = null, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(store);
    return Executor(store, arguments ?? [], cancellationToken);
  }

  public override string ToString() => Name;
}
