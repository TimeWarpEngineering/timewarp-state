#region Purpose
// Subscribes to NavigationManager.LocationChanged and truncates RouteStack to the URL that committed.
#endregion

#region Design
// The subscription is taken in the constructor, before any later NavigateTo, including a test double that raises
// LocationChanged inside NavigateTo. RouteState's DI constructor depends on this type, so the first resolution of
// RouteState subscribes. A prevented navigation does not raise LocationChanged, so Stay leaves the stack alone.
// Disposal removes the handler with the scope. Reconciliation is its own action, so it clones under
// StateTransactionBehavior the same way PushRouteInfo does, and an empty title keeps a stored title.
// A fault from Send, including one that completed synchronously, is logged here. NavigationManager would
// otherwise wrap that exception and fail the navigation.
#endregion

namespace TimeWarp.Features.Routing;

/// <summary>
/// Truncates <see cref="RouteState"/> to the URL of a navigation that committed.
/// </summary>
public sealed class RouteStackLocationReconciler : IDisposable
{
  private readonly NavigationManager NavigationManager;
  private readonly ISender<ClientPipeline> Sender;
  private readonly ILogger<RouteStackLocationReconciler> Logger;
  private bool Disposed;

  public RouteStackLocationReconciler
  (
    NavigationManager navigationManager,
    ISender<ClientPipeline> sender,
    ILogger<RouteStackLocationReconciler> logger
  )
  {
    ArgumentNullException.ThrowIfNull(navigationManager);
    ArgumentNullException.ThrowIfNull(sender);
    ArgumentNullException.ThrowIfNull(logger);
    NavigationManager = navigationManager;
    Sender = sender;
    Logger = logger;
    NavigationManager.LocationChanged += OnLocationChanged;
  }

  /// <inheritdoc />
  public void Dispose()
  {
    if (Disposed)
    {
      return;
    }

    Disposed = true;
    NavigationManager.LocationChanged -= OnLocationChanged;
  }

  private void OnLocationChanged(object? sender, LocationChangedEventArgs eventArgs)
  {
    try
    {
      ValueTask send = Sender.Send
      (
        new RouteState.ReconcileRouteStackActionSet.Action(eventArgs.Location),
        CancellationToken.None
      );

      if (send.IsCompleted)
      {
        send.GetAwaiter().GetResult();
        return;
      }

      _ = CompleteSendAsync(send, eventArgs.Location);
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
      LogReconciliationFailure(exception, eventArgs.Location);
    }
  }

  private async Task CompleteSendAsync(ValueTask send, string location)
  {
    try
    {
      await send.ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
      LogReconciliationFailure(exception, location);
    }
  }

  private void LogReconciliationFailure(Exception exception, string location)
  {
    Logger.LogError
    (
      exception,
      "Route stack reconciliation failed for {Location}.",
      location
    );
  }
}
