#region Purpose
// AddTimeWarpStateRouting registers RouteState and the location reconciler. AddTimeWarpStatePersistence registers IPersistenceService.
#endregion

#region Design
// RouteState is transient so a reset gets a fresh cancellation token. Its DI constructor depends on the scoped
// reconciler, so the first resolution subscribes to LocationChanged. Disposing the scope disposes the reconciler
// and drops that subscription. The routing handlers are linked at compile time by the host's generated mediator,
// so they need no registration.
// AddTimeWarpStatePersistence registers PersistenceService. The host still registers the Blazored storage
// services it uses. Those services are optional on PersistenceService.

// The routing action handlers (ChangeRoute/GoBack/PushRouteInfo) are linked by the consuming
// application's generated AddGeneratedMediator<ClientPipeline>(): this assembly carries
// [assembly: MediatorAssembly] and [assembly: MediatorScope(typeof(ClientPipeline))], so the
// TimeWarp.Mediator generator discovers them at compile time and no manual registration is needed.
#endregion

namespace TimeWarp.State.Plus.Extensions;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddTimeWarpStateRouting(this IServiceCollection serviceCollection)
  {
    serviceCollection.TryAddTransient<RouteState>();
    serviceCollection.TryAddScoped<RouteStackLocationReconciler>();

    return serviceCollection;
  }

  public static IServiceCollection AddTimeWarpStatePersistence(this IServiceCollection serviceCollection)
  {
    serviceCollection.TryAddScoped<PersistenceLoads>();
    serviceCollection.TryAddScoped<IPersistenceService, PersistenceService>();
    return serviceCollection;
  }
}
