#region Purpose
// The two contracts of the sample: add a role and remove a role.
#endregion

#region Design
// Plain records. The Description attribute becomes the action catalog entry's Description, because a declared action
// takes its catalog text from the contract (TimeWarp.State task 160).
#endregion

namespace Sample09Console.Features.Roles;

[System.ComponentModel.Description("Add a role.")]
public sealed record AddRole(string Name);

[System.ComponentModel.Description("Remove a role.")]
public sealed record RemoveRole(string Name);
