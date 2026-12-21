#region Purpose
// Fixie convention for the client integration tests: builds the client container against an in-process test server.
#endregion

#region Design
// Starts Test.App.Server with WebApplicationFactory and hands its HttpClient to the client services, so actions that
// call the API hit a real server. Registers AddGeneratedMediator<ClientPipeline> (with the test app's compile-time
// behaviors), AddTimeWarpState, AddTimeWarpStateBlazor and AddActionCatalog for Test.App.Client and TimeWarp.State.Plus.
// Test.App.Server is referenced with the TestAppServer extern alias: both hosts InternalsVisibleTo this
// assembly, so both internal AddGeneratedMediator extensions would be ambiguous. No Blazored storage is
// registered, so persistence is inert here.

// Need an HttpClient to talk to the Server side configured before calling AddTimeWarpState.
// AddGeneratedMediator<ClientPipeline>() is emitted by the TimeWarp.Mediator.Generators source
// generator into the Test.App.Client assembly. It weaves in every behavior that assembly declares
// at compile time via [assembly: MediatorBehavior] (mediator-behaviors.cs): PrePipelineNotificationRequestPreProcessor,
// PostPipelineNotificationRequestPostProcessor, PersistentStatePostProcessor, ActiveActionBehavior and
// EventStreamBehavior, all scoped to the client-scoped pipeline. This host registers no Blazored storage
// services, so PersistentStatePostProcessor is intentionally inert here (it logs
// PersistentStatePostProcessor_StorageNotRegistered and skips the save).
// Test.App.Server is referenced with Aliases=TestAppServer so its internal DI extension is not in scope.
#endregion

extern alias TestAppServer;

namespace Client.Integration.Tests.Infrastructure;

public class TestingConvention() : TimeWarp.Fixie.TestingConvention(ConfigureAdditionalServicesCallback)
{
  private static void ConfigureAdditionalServicesCallback(ServiceCollection serviceCollection)
  {
    WebApplicationFactory<TestAppServer::Test.App.Server.Program> serverWebApplicationFactory =
      new WebApplicationFactory<TestAppServer::Test.App.Server.Program>();
    HttpClient serverHttpClient = serverWebApplicationFactory.CreateClient();
  
    ConfigureWebAssemblyHost(serviceCollection, serverHttpClient);
  
    serviceCollection.AddSingleton(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
  }
  
  private static void ConfigureWebAssemblyHost(IServiceCollection serviceCollection, HttpClient serverHttpClient)
  {
    ClientHostBuilder clientHostBuilder = ClientHostBuilder.CreateDefault();
    ConfigureServices(clientHostBuilder.ServicesServiceCollection, serverHttpClient);
  
    ClientHost clientHost = clientHostBuilder.Build();
    serviceCollection.AddSingleton(clientHost);
  }
  
  private static void ConfigureServices(IServiceCollection serviceCollection, HttpClient serverHttpClient)
  {
    serviceCollection.AddSingleton(serverHttpClient);

    serviceCollection.AddGeneratedMediator<ClientPipeline>();

    serviceCollection.AddTimeWarpState
    (
      timeWarpStateOptions => timeWarpStateOptions.Assemblies =
        new[]
        {
          typeof(Test.App.Client.Program).GetTypeInfo().Assembly,
          typeof(TimeWarp.State.Plus.AssemblyMarker).GetTypeInfo().Assembly
        }
    );
    serviceCollection.AddTimeWarpStateBlazor();

    serviceCollection.AddActionCatalog
    (
      typeof(Test.App.Client.Program).Assembly,
      typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
    );

    serviceCollection.AddSingleton
    (
      new JsonSerializerOptions
      {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
      }
    );
  }
}
