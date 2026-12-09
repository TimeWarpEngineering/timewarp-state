#region Purpose
// Configuration options for TimeWarp.State, their validator, and the configuration exception thrown on invalid options.
#endregion

#region Design
// Options carry the IServiceCollection so extension methods can register services during configuration.
// CaptureRenderCaller defaults to false so production render paths skip StackTrace allocation.

// Assemblies whose generated state registrations AddTimeWarpState applies.
// Will default to the calling assembly.
// If the user specifies any assemblies they will have to specify the calling assembly also if they want it to be used.
// Use the StateTransactionBehavior (default) or not
// When true, a handler exception is published as ExceptionNotification and then rethrown so
// Send faults. Default false: the notification is published and Send returns the default
// response. OperationCanceledException is always rethrown after rollback. Cancellation is
// not a failure and is not published.
// Capture Class.Method of the caller of ShouldRender, SetParametersAsync,
// and StateHasChanged onto the public *WasCalledBy diagnostic properties.
// Default is false so production hot paths skip StackTrace allocation.
// Diagnostic pages that render those properties set this to true.
// Do not key this off log level; the strings are shown on screen, not only in logs.
// JSON options for persistence and, unless the telemetry options supply their own, telemetry snapshots.
// Defaults to camelCase with no JsonSerializerOptions.TypeInfoResolver.
// For trimming, AOT, and telemetry snapshots, set the resolver to a System.Text.Json.Serialization.JsonSerializerContext
// that lists each state: options.JsonSerializerOptions.TypeInfoResolver = AppStateJsonContext.Default.
// Analyzer TWS0013 reports a state the context does not list, and its code fix adds the [JsonSerializable] line.
#endregion

namespace TimeWarp.State;

public class TimeWarpStateOptions
{
  public IEnumerable<Assembly> Assemblies { get; set; }

  public bool UseStateTransactionBehavior { get; set; } = true;

  public bool RethrowHandlerExceptions { get; set; }

  public bool UseRouting { get; set; } = true;

  public bool CaptureRenderCaller { get; set; } = false;

  public JsonSerializerOptions JsonSerializerOptions { get; }
  
  public readonly IServiceCollection ServiceCollection;

  public TimeWarpStateOptions(IServiceCollection serviceCollection)
  {
    ServiceCollection = serviceCollection;
    Assemblies = Array.Empty<Assembly>();
    JsonSerializerOptions = new JsonSerializerOptions
    {
      PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
  }
}

public class TimeWarpStateOptionsValidator
{
  public static void Validate(TimeWarpStateOptions timeWarpStateOptions)
  {
    if (timeWarpStateOptions.Assemblies == null || !timeWarpStateOptions.Assemblies.Any())
    {
      throw new TimeWarpStateConfigurationException(nameof(timeWarpStateOptions.Assemblies), "At least one assembly must be specified.");
    }

    if (timeWarpStateOptions.ServiceCollection == null)
    {
      throw new TimeWarpStateConfigurationException(nameof(timeWarpStateOptions.ServiceCollection), "ServiceCollection must be provided.");
    }

    if (timeWarpStateOptions.JsonSerializerOptions == null)
    {
      throw new TimeWarpStateConfigurationException(nameof(timeWarpStateOptions.JsonSerializerOptions), "JsonSerializerOptions must be initialized.");
    }
  }
}


public class TimeWarpStateConfigurationException : Exception
{
  public string PropertyName { get; }

  public TimeWarpStateConfigurationException(string propertyName, string message)
    : base($"{propertyName}: {message}")
  {
    PropertyName = propertyName;
  }
}

