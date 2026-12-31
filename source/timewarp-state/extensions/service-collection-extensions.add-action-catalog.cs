#region Purpose
// AddActionCatalog: registers IActionCatalog and adds the generated [CatalogAction] entries from named assemblies.
#endregion

#region Design
// AddGeneratedActionCatalog takes GeneratedActionCatalog.All from each assembly directly.
// Reads each assembly's ActionCatalogProviderAttribute (emitted by the source generator) instead of scanning
// types. Each source is a singleton and IActionCatalog is TryAdd'ed, so the method can be called repeatedly.

// Registers IActionCatalog and adds the generated action catalog of each assembly.
// The service collection.
// Assemblies whose [CatalogAction] actions to include, for example typeof(Marker).Assembly.
// Assemblies without cataloged actions contribute nothing. Call again to add more.
// No global scanning: only the named assemblies are read. Permissions on entries are not enforced here.
#endregion

namespace TimeWarp.State;

public static partial class ServiceCollectionExtensions
{
  public static IServiceCollection AddActionCatalog
  (
    this IServiceCollection serviceCollection,
    params Assembly[] assemblies
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(assemblies);

    foreach (Assembly assembly in assemblies)
    {
      ActionCatalogProviderAttribute? actionCatalogProviderAttribute = assembly.GetCustomAttribute<ActionCatalogProviderAttribute>();
      if (actionCatalogProviderAttribute is not null)
      {
        serviceCollection.AddSingleton(new ActionCatalogSource(actionCatalogProviderAttribute.Entries));
      }
    }

    return AddCatalogService(serviceCollection);
  }

  public static IServiceCollection AddGeneratedActionCatalog
  (
    this IServiceCollection serviceCollection,
    IReadOnlyList<ActionCatalogEntry> entries
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(entries);
    serviceCollection.AddSingleton(new ActionCatalogSource(entries));
    return AddCatalogService(serviceCollection);
  }

  private static IServiceCollection AddCatalogService(IServiceCollection serviceCollection)
  {
    serviceCollection.TryAddSingleton<IActionCatalog>(static serviceProvider =>
      new ActionCatalog(serviceProvider.GetServices<ActionCatalogSource>()));
    return serviceCollection;
  }
}
