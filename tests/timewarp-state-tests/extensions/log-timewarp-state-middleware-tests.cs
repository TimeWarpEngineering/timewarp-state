#region Purpose
// LogTimeWarpStateMiddleware lists manifest version 2 requests and behavior simple names in pipeline order.
#endregion

#region Design
// The same behavior occurs on two requests and appears once in first-seen order.
#endregion

namespace LogTimeWarpStateMiddlewareTests;

public class Should_
{
  public static void List_Manifest_Behaviors_In_Pipeline_Order()
  {
    const string ManifestJson =
      """
      {
        "version": 2,
        "namespace": "LogTimeWarpStateMiddlewareTests",
        "requests": [
          {
            "request": "TouchAction",
            "kind": "Action",
            "scope": "ClientPipeline",
            "handler": "TouchHandler",
            "behaviors": [
              "TimeWarp.State.StateTransactionBehavior<TouchAction, int>",
              "TimeWarp.State.StateInitializationPreProcessor<TouchAction, int>",
              "RegistrationProbeBehavior<TouchAction, int>"
            ]
          },
          {
            "request": "OtherAction",
            "kind": "Query",
            "handler": "OtherHandler",
            "behaviors": [
              "TimeWarp.State.StateTransactionBehavior<OtherAction, Unit>"
            ]
          }
        ],
        "notifications": [],
        "membership": []
      }
      """;

    CaptureLogger captureLogger = new();
    captureLogger.LogTimeWarpStateMiddleware(ManifestJson);

    string message = captureLogger.Message.ShouldNotBeNull();
    message.ShouldContain("TimeWarp State (TimeWarp.Mediator) Pipeline Behavior Registrations:");
    message.ShouldContain("MediatorManifest version 2");
    message.ShouldContain("Requests:");
    message.ShouldContain("1. TouchAction (kind Action, scope ClientPipeline)");
    message.ShouldContain("2. OtherAction (kind Query, scope unscoped)");
    message.ShouldContain("Behaviors (in pipeline order):");
    message.ShouldContain("1. StateTransactionBehavior");
    message.ShouldContain("2. StateInitializationPreProcessor");
    message.ShouldContain("3. RegistrationProbeBehavior");
    message.ShouldNotContain("4. StateTransactionBehavior");
    message.ShouldNotContain("profile");
  }

  private sealed class CaptureLogger : ILogger
  {
    public string? Message { get; private set; }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>
    (
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter
    )
    {
      Message = formatter(state, exception);
    }
  }
}
