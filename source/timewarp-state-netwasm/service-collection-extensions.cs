#region Purpose
// Compose generated state registration with scoped NetWasm.UI signals.
#endregion

namespace TimeWarp.State.NetWasm;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddTimeWarpStateNetWasm
  (
    this IServiceCollection services,
    Action<IServiceCollection> register,
    Action<TimeWarpStateOptions>? configure = null
  )
  {
    services.AddGeneratedTimeWarpState(register, configure);
    services.TryAddScoped(static serviceProvider => new StateSignals(
      serviceProvider.GetRequiredService<IStore>(), serviceProvider.GetService<ILogger<StateSignals>>()));
    return services;
  }
}
