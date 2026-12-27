#region Purpose
// Notification carrying the type of a request whose handler threw and the exception. StateTransactionBehavior
// publishes it after restoring the original state.
#endregion

#region Design
// Immutable INotification (get-only properties set in the constructor). Apps subscribe with an
// INotificationHandler to report errors.
#endregion

namespace TimeWarp.Features.StateTransactions;

public class ExceptionNotification : INotification
{
  public ExceptionNotification(Type requestType, Exception exception)
  {
    RequestType = requestType;
    Exception = exception;
  }

  public Type RequestType { get; }

  public string RequestName => RequestType.FullName ?? RequestType.Name;

  public Exception Exception { get; }
}
