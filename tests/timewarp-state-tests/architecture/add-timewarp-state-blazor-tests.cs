#region Purpose
// Proves AddTimeWarpStateBlazor registers the Blazor services once, in either order relative to AddTimeWarpState,
// that AddJavaScriptDispatch registers JsonRequestHandler on its own, and that a host can validate the
// container without a Redux DevTools registration.
#endregion

#region Design
// The registration tests inspect ServiceDescriptors. ValidateOnBuild_Without_ReduxDevTools builds a provider
// the way a Development host does. ContainerProbeAction is public so the mediator generator emits
// AddGeneratedMediator<ClientPipeline> and links every handler the referenced Blazor assembly exposes.
// ValidateOnBuild cannot inspect mediator factories. Capture concrete library registrations before adding
// host services and resolve them in a scope to detect missing dependencies. This excludes test fixtures.

// The test assembly's fixture states take services a host does not register. Scan the library instead.
// Public so the mediator generator links it. A private request is invisible to that generator, and then
// AddGeneratedMediator<ClientPipeline> is not emitted and referenced handlers are not registered.
#endregion

namespace AddTimeWarpStateBlazorTests;

public class Should_
{
  public static void Register_Blazor_Services_After_AddTimeWarpState()
  {
    ServiceCollection serviceCollection = new();

    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(Should_).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();

    AssertBlazorServicesRegisteredOnce(serviceCollection);
  }

  public static void Register_Blazor_Services_Before_AddTimeWarpState_And_Twice()
  {
    ServiceCollection serviceCollection = new();

    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(Should_).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();

    AssertBlazorServicesRegisteredOnce(serviceCollection);
  }

  public static void Register_JsonRequestHandler_From_AddJavaScriptDispatch()
  {
    ServiceCollection serviceCollection = new();

    serviceCollection.AddJavaScriptDispatch(_ => { });
    serviceCollection.AddTimeWarpStateBlazor();

    Count<JsonRequestHandler>(serviceCollection).ShouldBe(1);
  }

  private static void AssertBlazorServicesRegisteredOnce(ServiceCollection serviceCollection)
  {
    Count<JsonRequestHandler>(serviceCollection).ShouldBe(1);
    Count<JavaScriptDispatchRegistry>(serviceCollection).ShouldBe(1);
    Count<IStateRenderKind>(serviceCollection).ShouldBe(1);
  }

  public static void KeepTheFirstObservedRenderKind()
  {
    StateRenderKind stateRenderKind = new();
    stateRenderKind.Name.ShouldBeNull();
    stateRenderKind.Observe(isInteractive: false);
    stateRenderKind.Name.ShouldBe(StateRenderKinds.Prerender);
    stateRenderKind.Observe(isInteractive: true);
    stateRenderKind.Name.ShouldBe(StateRenderKinds.Prerender);
  }

  public static void ValidateOnBuild_Without_ReduxDevTools()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    Assembly[] libraryAssemblies =
    [
      typeof(TimeWarpStateOptions).Assembly,
      typeof(TimeWarp.State.Blazor.AssemblyMarker).Assembly
    ];
    Type[] handlerTypes = serviceCollection
      .Select(serviceDescriptor => serviceDescriptor.ServiceType)
      .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && libraryAssemblies.Contains(type.Assembly))
      .Distinct()
      .ToArray();
    handlerTypes.ShouldContain(typeof(StateLoadedRenderHandler));

    serviceCollection.AddSingleton<IJSRuntime, NullJsRuntime>();
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(TimeWarpStateOptions).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider
    (
      new ServiceProviderOptions
      {
        ValidateOnBuild = true,
        ValidateScopes = true
      }
    );

    using IServiceScope serviceScope = serviceProvider.CreateScope();
    serviceScope.ServiceProvider.GetRequiredService<IStore>().ShouldNotBeNull();
    foreach (Type handlerType in handlerTypes)
    {
      serviceScope.ServiceProvider.GetRequiredService(handlerType);
    }
  }

  public sealed class ContainerProbeAction : IAction;

  public sealed class ContainerProbeHandler : IRequestHandler<ContainerProbeAction>
  {
    public ValueTask Handle(ContainerProbeAction request, CancellationToken cancellationToken) => ValueTask.CompletedTask;
  }

  private static int Count<T>(ServiceCollection serviceCollection) =>
    serviceCollection.Count(serviceDescriptor => serviceDescriptor.ServiceType == typeof(T));

  private sealed class NullJsRuntime : IJSRuntime
  {
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
  }
}
