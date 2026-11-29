#region Purpose
// AddTimeWarpStateRouting registers RouteState and the location reconciler. AddTimeWarpStatePersistence registers IPersistenceService.
#endregion

#region Design
// RouteState and RouteStackLocationReconciler are TryAddScoped. RouteState's DI constructor depends on the
// reconciler, so the first resolution subscribes to LocationChanged. Disposing the scope disposes the reconciler
// and drops that subscription. The routing handlers are linked at compile time by the host's generated mediator,
// so they need no registration.
// AddTimeWarpStatePersistence registers PersistenceService. The host still registers the Blazored storage
// services it uses. Those services are optional on PersistenceService.
#endregion

namespace TimeWarp.State.Plus.Extensions;

public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Register TimeWarp.State.Plus Routing 
  /// </summary>
  /// <param name="serviceCollection"></param>
  public static IServiceCollection AddTimeWarpStateRouting(this IServiceCollection serviceCollection)
  {
    serviceCollection.TryAddScoped<RouteState>();
    serviceCollection.TryAddScoped<RouteStackLocationReconciler>();
    // The routing action handlers (ChangeRoute/GoBack/PushRouteInfo) are linked by the consuming
    // application's generated AddGeneratedMediator<ClientPipeline>(): this assembly carries
    // [assembly: MediatorAssembly] and [assembly: MediatorScope(typeof(ClientPipeline))], so the
    // TimeWarp.Mediator generator discovers them at compile time and no manual registration is needed.

    return serviceCollection;
  }

  /// <summary>
  /// Registers <see cref="IPersistenceService"/>. The host still calls the Blazored storage helpers it uses.
  /// </summary>
  public static IServiceCollection AddTimeWarpStatePersistence(this IServiceCollection serviceCollection)
  {
    serviceCollection.TryAddScoped<IPersistenceService, PersistenceService>();
    return serviceCollection;
  }
}
