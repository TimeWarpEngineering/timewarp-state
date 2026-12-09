#region Purpose
// Role state for the declared-actions sample: the role names, changed only through the generated actions.
#endregion

#region Design
// [ContractState] names the contracts. The sibling generator emits AddRoleActionSet and RemoveRoleActionSet in this
// class, and their Handlers call OnAddRole and OnRemoveRole. TimeWarp.State emits AddRole(action) and
// RemoveRole(action) from the declaration, although it never sees the emitted Actions.

// The role names; changed only through the AddRole and RemoveRole actions.
#endregion

namespace Sample09Console.Features.Roles;

[ContractState(typeof(AddRole), typeof(RemoveRole))]
public sealed partial class RoleState : State<RoleState>
{
  private readonly List<string> RoleNames = [];

  public IReadOnlyList<string> Roles => RoleNames;

  public override void Initialize() => RoleNames.Clear();

  private void OnAddRole(AddRole addRole) => RoleNames.Add(addRole.Name);

  private void OnRemoveRole(RemoveRole removeRole) => RoleNames.Remove(removeRole.Name);
}
