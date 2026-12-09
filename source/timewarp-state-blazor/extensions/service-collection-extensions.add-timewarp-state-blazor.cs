#region Purpose
// AddTimeWarpStateBlazor registers render subscriptions, JavaScript dispatch, and the render-kind record.
// It does not register HttpClient. A server host that needs one calls AddHttpClient or registers its own.
#endregion

#region Design
// TryAdd and JavaScriptDispatchRegistry.GetOrAdd make the call idempotent and order-independent
// relative to AddJavaScriptDispatch. IStateRenderKind is scoped like Store: one kind per circuit
// or prerender request. Components write it from RendererInfo before the first GetState.

// Registers Blazor features on top of AddTimeWarpState:
// render subscriptions, JavaScript dispatch, and IStateRenderKind.
// This method does not register HttpClient. A server host that injects one registers it,
// for example builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(sp.GetRequiredService<NavigationManager>().BaseUri) })
// or AddHttpClient.
// Call this from Blazor hosts. Without it, RenderSubscriptionsPostProcessor cannot be
// constructed and components do not re-render after an action.
#endregion

namespace TimeWarp.State;

public static partial class ServiceCollectionExtensions
{
  public static IServiceCollection AddTimeWarpStateBlazor(this IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);

    serviceCollection.TryAddScoped<JsonRequestHandler>();
    JavaScriptDispatchRegistry.GetOrAdd(serviceCollection);
    serviceCollection.TryAddScoped<RenderSubscriptionContext>();
    serviceCollection.TryAddScoped<IStateRenderKind, StateRenderKind>();

    return serviceCollection;
  }
}
