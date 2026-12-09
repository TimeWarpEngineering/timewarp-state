#region Purpose
// AddJavaScriptDispatch: allow-lists the actions JavaScript may dispatch through timeWarpState.DispatchRequest.
#endregion

#region Design
// Opt-in: nothing is dispatchable until allowed. A builder writes into the shared JavaScriptDispatchRegistry
// (GetOrAdd on the service collection), so call order relative to AddTimeWarpState does not matter.
// JsonRequestHandler is also registered here so allowed actions have a handler without AddTimeWarpStateBlazor.

// Allows JavaScript to dispatch the given actions through timeWarpState.DispatchRequest.
// Nothing is dispatchable from JavaScript until it is allowed here.
// The service collection.
// Allows actions, for example b => b.Allow<CounterState.IncrementCountActionSet.Action>().
// Call again to allow more. Order relative to AddTimeWarpState does not matter.
#endregion

namespace TimeWarp.State;

public static partial class ServiceCollectionExtensions
{
  public static IServiceCollection AddJavaScriptDispatch
  (
    this IServiceCollection serviceCollection,
    Action<JavaScriptDispatchBuilder> configure
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(configure);

    configure(new JavaScriptDispatchBuilder(JavaScriptDispatchRegistry.GetOrAdd(serviceCollection)));
    serviceCollection.TryAddScoped<JsonRequestHandler>();
    return serviceCollection;
  }
}
