#region Purpose
// Registers telemetry options and the per-scope snapshot cache with TryAdd.
#endregion

#region Design
// Options are built eagerly from the configure callback and registered as a singleton; StateSnapshotCache is
// scoped (one per Blazor circuit or WASM app). Both use TryAdd so a host can replace them.

// Registers TimeWarpStateTelemetryOptions and StateSnapshotCache.
// Uses TryAdd* so a host can replace either registration.
// The service collection.
// Optional snapshot and serializer configuration.
// The same service collection.
#endregion

namespace TimeWarp.State.Telemetry;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddTimeWarpStateTelemetry
  (
    this IServiceCollection serviceCollection,
    Action<TimeWarpStateTelemetryOptions>? configure = null
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);

    TimeWarpStateTelemetryOptions timeWarpStateTelemetryOptions = new();
    configure?.Invoke(timeWarpStateTelemetryOptions);
    serviceCollection.TryAddSingleton(timeWarpStateTelemetryOptions);
    serviceCollection.TryAddScoped<StateSnapshotCache>();
    return serviceCollection;
  }
}
