#region Purpose
// Read-only access to every cataloged action from the assemblies registered with AddActionCatalog.
#endregion

#region Design
// Small interface (Entries in registration order, Find by ordinal name) so consumers and tests depend on the
// abstraction, not the ActionCatalog implementation.

// All cataloged actions from the assemblies registered with
// ServiceCollectionExtensions.AddActionCatalog(IServiceCollection, Assembly[]).
#endregion

namespace TimeWarp.State;

public interface IActionCatalog
{
  IReadOnlyList<ActionCatalogEntry> Entries { get; }

  ActionCatalogEntry? Find(string name);
}
