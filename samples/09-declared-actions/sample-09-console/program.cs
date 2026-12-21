#region Purpose
// Console host that dispatches actions another generator emits, through the methods, catalog and manifest
// TimeWarp.State generates from a GeneratedRequestPattern declaration.
#endregion

#region Design
// AddRole goes through the generated RoleState.AddRole(action) method, RemoveRole through the generated action catalog
// entry, so both State outputs are exercised. The manifest lists both actions with origin "declared". The process
// prints three lines and exits 0 when the roles end as [Editor] and both manifest rows are declared.

// Runs the sample; returns 0 when every check passes.
#endregion

namespace Sample09Console;

public static class Program
{
  public static async Task<int> Main()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(Program).Assembly]);
    serviceCollection.AddActionCatalog(typeof(Program).Assembly);

    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    IStore store = serviceProvider.GetRequiredService<IStore>();
    RoleState roleState = store.GetState<RoleState>();

    await roleState.AddRole(new RoleState.AddRoleActionSet.Action(new AddRole("Admin")));
    await roleState.AddRole(new RoleState.AddRoleActionSet.Action(new AddRole("Editor")));

    ActionCatalogEntry actionCatalogEntry = serviceProvider.GetRequiredService<IActionCatalog>().Find("Role.RemoveRole")
      ?? throw new InvalidOperationException("Role.RemoveRole is not in the action catalog.");
    await actionCatalogEntry.Execute(store, [new RoleState.RemoveRoleActionSet.Action(new RemoveRole("Admin"))]);

    IReadOnlyList<string> roles = store.GetState<RoleState>().Roles;
    StateManifestState stateManifestState = StateManifest.FromAssembly(typeof(Program).Assembly)!.States.Single();
    string[] declared = [.. stateManifestState.Actions.Where(stateManifestAction => stateManifestAction.IsDeclared).Select(stateManifestAction => stateManifestAction.Method ?? stateManifestAction.Name)];

    Terminal.WriteLine($"Roles={string.Join(",", roles)}");
    Terminal.WriteLine($"Catalog={actionCatalogEntry.Name}: {actionCatalogEntry.Description}");
    Terminal.WriteLine($"Declared={string.Join(",", declared)}");
    return roles.SequenceEqual(["Editor"]) && declared.SequenceEqual(["AddRole", "RemoveRole"]) ? 0 : 1;
  }
}
