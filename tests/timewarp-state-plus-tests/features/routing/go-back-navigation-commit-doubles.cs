#region Purpose
// Navigation, sender, and script doubles for the GoBack commit tests.
#endregion

#region Design
// GuardingNavigationManager runs NotifyLocationChangingAsync inside NavigateTo and skips the URI update when a
// handler calls PreventNavigation. ReconcileSender can return a completed fault so the location handler's
// synchronous path is covered. These types stay nested in the test class so the cases are the only public surface.
#endregion

namespace GoBackNavigationCommit_;

public partial class GoBackNavigationCommit_Should
{
  private sealed class World
  (
    RouteState routeState,
    GuardingNavigationManager navigation,
    ReconcileSender sender,
    RouteStackLocationReconciler reconciler,
    TitleJsRuntime js,
    RouteState.GoBackActionSet.Handler goBack,
    RouteState.ChangeRouteActionSet.Handler changeRoute,
    RouteState.PushRouteInfoActionSet.Handler push
  )
  {
    public RouteState RouteState { get; } = routeState;
    public GuardingNavigationManager Navigation { get; } = navigation;
    public ReconcileSender Sender { get; } = sender;
    public RouteStackLocationReconciler Reconciler { get; } = reconciler;
    public TitleJsRuntime Js { get; } = js;
    public RouteState.GoBackActionSet.Handler GoBack { get; } = goBack;
    public RouteState.ChangeRouteActionSet.Handler ChangeRoute { get; } = changeRoute;
    public RouteState.PushRouteInfoActionSet.Handler Push { get; } = push;
  }

  private sealed class ReconcileSender : ISender<ClientPipeline>
  {
    public RouteState.ReconcileRouteStackActionSet.Handler? Handler { get; set; }

    public int Sends { get; private set; }

    public Exception? Fault { get; set; }

    public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
      if (Fault is not null)
      {
        return ValueTask.FromException<TResponse>(Fault);
      }

      Dispatch(request, cancellationToken);
      return ValueTask.FromResult(default(TResponse)!);
    }

    public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
    {
      if (Fault is not null)
      {
        return ValueTask.FromException(Fault);
      }

      Dispatch(request, cancellationToken);
      return ValueTask.CompletedTask;
    }

    public ValueTask<object?> Send(object request, CancellationToken cancellationToken = default)
    {
      if (Fault is not null)
      {
        return ValueTask.FromException<object?>(Fault);
      }

      Dispatch(request, cancellationToken);
      return ValueTask.FromResult<object?>(null);
    }

    private void Dispatch(object request, CancellationToken cancellationToken)
    {
      if (request is not RouteState.ReconcileRouteStackActionSet.Action action)
      {
        return;
      }

      if (Handler is null)
      {
        throw new InvalidOperationException("The reconcile handler is not attached.");
      }

      Sends++;
      Handler.Handle(action, cancellationToken).AsTask().GetAwaiter().GetResult();
    }
  }

  private sealed class GuardingNavigationManager : NavigationManager
  {
    public GuardingNavigationManager(string uri) => Initialize("http://localhost/", uri);

    public void SetUri(string uri) => Uri = uri;

    public void RaiseLocationChanged() => NotifyLocationChanged(isInterceptedLink: false);

    protected override void SetNavigationLockState(bool value)
    {
      // The base method throws. This override is what lets RegisterLocationChangingHandler record handlers.
    }

    protected override void NavigateToCore(string uri, bool forceLoad) =>
      CommitIfAllowed(uri, historyEntryState: null);

    protected override void NavigateToCore(string uri, NavigationOptions options) =>
      CommitIfAllowed(uri, options.HistoryEntryState);

    private void CommitIfAllowed(string uri, string? historyEntryState)
    {
      bool accepted = NotifyLocationChangingAsync(uri, historyEntryState, isNavigationIntercepted: false)
        .AsTask()
        .GetAwaiter()
        .GetResult();

      if (!accepted)
      {
        return;
      }

      Uri = ToAbsoluteUri(uri).ToString();
      NotifyLocationChanged(isInterceptedLink: false);
    }
  }

  private sealed class TitleJsRuntime : IJSRuntime
  {
    public string Title { get; set; } = "";

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
      if (identifier != "import")
      {
        throw new InvalidOperationException($"Unexpected JS identifier: {identifier}");
      }

      return new ValueTask<TValue>((TValue)(object)new TitleModule(Title));
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      if (identifier != "import")
      {
        throw new InvalidOperationException($"Unexpected JS identifier: {identifier}");
      }

      return new ValueTask<TValue>((TValue)(object)new TitleModule(Title));
    }

    private sealed class TitleModule(string title) : IJSObjectReference
    {
      public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
      {
        if (identifier != "getDocumentTitle")
        {
          throw new InvalidOperationException($"Unexpected JS identifier: {identifier}");
        }

        return new ValueTask<TValue>((TValue)(object)title);
      }

      public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
      {
        if (identifier != "getDocumentTitle")
        {
          throw new InvalidOperationException($"Unexpected JS identifier: {identifier}");
        }

        return new ValueTask<TValue>((TValue)(object)title);
      }

      public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
  }

  private sealed class CapturingLogger : ILogger<RouteStackLocationReconciler>
  {
    public List<Exception> Exceptions { get; } = [];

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
      if (exception is not null)
      {
        Exceptions.Add(exception);
      }
    }
  }
}
