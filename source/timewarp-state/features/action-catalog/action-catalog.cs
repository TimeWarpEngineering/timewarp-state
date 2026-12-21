#region Purpose
// Aggregates per-assembly generated registries into one IActionCatalog.
#endregion

#region Design
// Each AddActionCatalog call registers one ActionCatalogSource per assembly. Duplicate names across
// assemblies throw here; TWS0006 catches duplicates within one assembly at compile time.

// One assembly's generated entries, registered by
// ServiceCollectionExtensions.AddActionCatalog(IServiceCollection, Assembly[]).
// The assembly's cataloged actions.
// Default IActionCatalog over every registered ActionCatalogSource.
// Builds the catalog. Throws when two assemblies declare the same catalog name.
#endregion

namespace TimeWarp.State;

public sealed record ActionCatalogSource(IReadOnlyList<ActionCatalogEntry> Entries);

public sealed class ActionCatalog : IActionCatalog
{
  private readonly Dictionary<string, ActionCatalogEntry> EntriesByName;

  public ActionCatalog(IEnumerable<ActionCatalogSource> sources)
  {
    ArgumentNullException.ThrowIfNull(sources);
    List<ActionCatalogEntry> entries = [];
    EntriesByName = new Dictionary<string, ActionCatalogEntry>(StringComparer.Ordinal);

    foreach (ActionCatalogEntry actionCatalogEntry in sources.SelectMany(actionCatalogSource => actionCatalogSource.Entries))
    {
      if (!EntriesByName.TryAdd(actionCatalogEntry.Name, actionCatalogEntry))
      {
        if (ReferenceEquals(EntriesByName[actionCatalogEntry.Name], actionCatalogEntry)) continue;
        throw new InvalidOperationException
        (
          $"Action catalog name '{actionCatalogEntry.Name}' is declared by both {EntriesByName[actionCatalogEntry.Name].ActionType} and {actionCatalogEntry.ActionType}."
        );
      }

      entries.Add(actionCatalogEntry);
    }

    Entries = entries;
  }

  public IReadOnlyList<ActionCatalogEntry> Entries { get; }

  public ActionCatalogEntry? Find(string name) => EntriesByName.GetValueOrDefault(name);
}
