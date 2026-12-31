#region Purpose
// AddTimeWarpState: registers the Store, Subscriptions, timeWarpStateOptions, and the generated state registrations.
#endregion

#region Design
// AddTimeWarpState preserves calling assembly discovery and the open logger fallback for existing hosts.
// AddGeneratedTimeWarpState takes GeneratedStateRegistration.Register directly from each assembly.
// Both paths use closed scoped factories and honor host overrides. The application registers the mediator
// separately. StateTransactionBehavior reads the configured options when it runs.
#endregion

namespace TimeWarp.State;

public static partial class ServiceCollectionExtensions
{
  public static IServiceCollection AddTimeWarpState
  (
    this IServiceCollection serviceCollection,
    Action<TimeWarpStateOptions>? configureTimeWarpStateOptionsAction = null
  )
  {
    TimeWarpStateOptions timeWarpStateOptions = new(serviceCollection);
    configureTimeWarpStateOptionsAction?.Invoke(timeWarpStateOptions);

    if (!timeWarpStateOptions.Assemblies.Any())
    {
      timeWarpStateOptions.Assemblies = [Assembly.GetCallingAssembly()];
    }

    AddCore(serviceCollection, timeWarpStateOptions);
    serviceCollection.TryAddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
    StateRegistrationRegistry.Apply(serviceCollection, timeWarpStateOptions.Assemblies);
    return serviceCollection;
  }

  public static IServiceCollection AddGeneratedTimeWarpState
  (
    this IServiceCollection serviceCollection,
    Action<IServiceCollection> register,
    Action<TimeWarpStateOptions>? configure = null
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(register);
    TimeWarpStateOptions timeWarpStateOptions = new(serviceCollection);
    configure?.Invoke(timeWarpStateOptions);
    AddCore(serviceCollection, timeWarpStateOptions);
    register(serviceCollection);
    return serviceCollection;
  }

  private static void AddCore(IServiceCollection serviceCollection, TimeWarpStateOptions timeWarpStateOptions)
  {
    serviceCollection.TryAddScoped(static serviceProvider =>
      new Subscriptions(serviceProvider.GetService<ILogger<Subscriptions>>() ?? NullLogger<Subscriptions>.Instance));
    serviceCollection.TryAddScoped<IStore>(static serviceProvider => new Store(
      serviceProvider.GetService<ILogger<Store>>() ?? NullLogger<Store>.Instance,
      serviceProvider,
      serviceProvider.GetRequiredService<IPublisher<ClientPipeline>>()));
    serviceCollection.TryAddSingleton(timeWarpStateOptions);
  }
}
