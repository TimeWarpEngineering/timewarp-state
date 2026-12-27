#region Purpose
// Logs kind, scope, and pipeline-order behaviors from a host MediatorManifest JSON document.
#endregion

#region Design
// Each report takes both requests and behavior order from the same host manifest.
#endregion

namespace TimeWarp.State;

public static class LoggerExtensions
{
  public static void LogTimeWarpStateMiddleware
  (
    this ILogger logger,
    string mediatorManifestJson
  )
  {
    ArgumentNullException.ThrowIfNull(logger);
    PipelineBehaviorRegistry pipelineBehaviorRegistry = PipelineBehaviorRegistry.Read(mediatorManifestJson);

    StringBuilder stringBuilder = new("TimeWarp State (TimeWarp.Mediator) Pipeline Behavior Registrations:");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("MediatorManifest version 2");
    stringBuilder.AppendLine();

    IReadOnlyList<PipelineBehaviorRegistry.ManifestRequest> requests = pipelineBehaviorRegistry.Requests;
    stringBuilder.AppendLine("Requests:");
    for (int i = 0; i < requests.Count; i++)
    {
      PipelineBehaviorRegistry.ManifestRequest manifestRequest = requests[i];
      string scope = manifestRequest.Scope is null ? "unscoped" : manifestRequest.Scope;
      stringBuilder.AppendLine($"  {i + 1}. {manifestRequest.Request} (kind {manifestRequest.Kind}, scope {scope})");
    }

    stringBuilder.AppendLine();
    AppendComponentOrder(stringBuilder, "Behaviors (in pipeline order)", pipelineBehaviorRegistry.BehaviorNames);
    logger.LogInformation(stringBuilder.ToString());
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
