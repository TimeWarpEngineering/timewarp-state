#region Purpose
// Base class for client integration tests: resolves the store, sender, subscriptions and render context.
#endregion

#region Design
// Each BaseTest instance creates its own DI scope from the shared ClientHost, so scoped services (IStore,
// Subscriptions) are not shared between instances but the host is. Send goes through ISender<ClientPipeline>, the real
// pipeline with all behaviors.
#endregion

namespace TestApp.Client.Integration.Tests.Infrastructure;

public abstract class BaseTest
{
  private readonly ISender<ClientPipeline> Sender;
  protected readonly IStore Store;
  protected readonly Subscriptions Subscriptions;
  protected readonly RenderSubscriptionContext RenderSubscriptionContext;

  protected BaseTest(ClientHost clientHost)
  {
    IServiceScopeFactory serviceScopeFactory = clientHost.ServiceProvider.GetService<IServiceScopeFactory>()!;
    IServiceScope serviceScope = serviceScopeFactory.CreateScope();
    ServiceProvider = serviceScope.ServiceProvider;
    Sender = ServiceProvider.GetService<ISender<ClientPipeline>>()!;
    Store = ServiceProvider.GetService<IStore>()!;
    Subscriptions = ServiceProvider.GetService<Subscriptions>()!;
    RenderSubscriptionContext = ServiceProvider.GetService<RenderSubscriptionContext>()!;
  }

  protected IServiceProvider ServiceProvider { get; }

  protected async Task Send(IRequest request) => await Sender.Send(request);
}
