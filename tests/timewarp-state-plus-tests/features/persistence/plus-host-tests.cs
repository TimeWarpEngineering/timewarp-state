#region Purpose
// Verify that a Plus host starts with Development service validation and no persistence registration.
#endregion

#region Design
// The public SaveAction handlers in the round-trip fixtures let the generator link the referenced Plus handlers.
// ValidateOnBuild cannot inspect mediator factories. Capture concrete library registrations before adding
// host services and resolve them in a scope. Scan only Plus for states to keep test fixtures out of the host.
#endregion

[assembly: MediatorScope(typeof(ClientPipeline))]

namespace PlusHostTests;

public class Should_
{
  public static void ValidateOnBuild_Without_Persistence()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    Assembly[] libraryAssemblies =
    [
      typeof(TimeWarpStateOptions).Assembly,
      typeof(TimeWarp.State.Blazor.AssemblyMarker).Assembly,
      typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
    ];
    Type[] handlerTypes = serviceCollection
      .Select(serviceDescriptor => serviceDescriptor.ServiceType)
      .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && libraryAssemblies.Contains(type.Assembly))
      .Distinct()
      .ToArray();
    handlerTypes.ShouldContain(typeof(LoadPersistentStateRequestHandler));

    serviceCollection.AddOptions();
    serviceCollection.AddSingleton(A.Fake<NavigationManager>());
    serviceCollection.AddSingleton(A.Fake<IJSRuntime>());
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddTimeWarpStateRouting();

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider
    (
      new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
    );
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    serviceScope.ServiceProvider.GetService<IPersistenceService>().ShouldBeNull();
    serviceScope.ServiceProvider.GetRequiredService<IStore>().ShouldNotBeNull();
    foreach (Type handlerType in handlerTypes)
    {
      serviceScope.ServiceProvider.GetRequiredService(handlerType);
    }
  }
}
