#region Purpose
// Logs kind, scope, and pipeline-order behaviors from a host MediatorManifest JSON document.
#endregion

#region Design
// 15.0 weaves behaviors and does not register IPipelineBehavior<,>, so the service collection is not
// the pipeline. The host passes MediatorManifest.Json. GetComponentOrder keeps its signature and
// returns the distinct simple names from the last Read when the caller asks for IPipelineBehavior<,>.
// Any other component type returns an empty list. The service collection argument is validated and
// is not scanned.

// Logs the requests and behaviors in mediatorManifestJson.
// The host service collection. It is not scanned.
// Logger that receives the pipeline report.
// MediatorManifest.Json from this host.
// Lists distinct behavior simple names from the manifest last read into PipelineBehaviorRegistry.
// Only IPipelineBehavior<,> returns names. The list is manifest order, not service-collection order.
// A call before LogTimeWarpStateMiddleware or PipelineBehaviorRegistry.Read returns an empty list.
#endregion

namespace TimeWarp.State;

public static partial class ServiceCollectionExtensions
{
  public static void LogTimeWarpStateMiddleware
  (
    this IServiceCollection serviceCollection,
    ILogger logger,
    string mediatorManifestJson
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(logger);
    PipelineBehaviorRegistry.Read(mediatorManifestJson);

    StringBuilder stringBuilder = new("TimeWarp State (TimeWarp.Mediator) Pipeline Behavior Registrations:");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("MediatorManifest version 2");
    stringBuilder.AppendLine();

    IReadOnlyList<PipelineBehaviorRegistry.ManifestRequest> requests = PipelineBehaviorRegistry.Requests;
    stringBuilder.AppendLine("Requests:");
    for (int i = 0; i < requests.Count; i++)
    {
      PipelineBehaviorRegistry.ManifestRequest manifestRequest = requests[i];
      string scope = manifestRequest.Scope is null ? "unscoped" : manifestRequest.Scope;
      stringBuilder.AppendLine($"  {i + 1}. {manifestRequest.Request} (kind {manifestRequest.Kind}, scope {scope})");
    }

    stringBuilder.AppendLine();
    AppendComponentOrder(stringBuilder, "Behaviors (in pipeline order)", PipelineBehaviorRegistry.BehaviorNames());
    logger.LogInformation(stringBuilder.ToString());
  }

  public static List<string> GetComponentOrder(this IServiceCollection serviceCollection, Type componentType)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(componentType);
    if (componentType != typeof(IPipelineBehavior<,>))
    {
      return [];
    }

    return PipelineBehaviorRegistry.BehaviorNames().ToList();
  }

  private static void AppendComponentOrder(StringBuilder stringBuilder, string componentType, IReadOnlyList<string> order)
  {
    stringBuilder.AppendLine($"{componentType}:");
    for (int i = 0; i < order.Count; i++)
    {
      stringBuilder.AppendLine($"  {i + 1}. {order[i]}");
    }

    stringBuilder.AppendLine();
  }
}
