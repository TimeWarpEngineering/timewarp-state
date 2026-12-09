#region Purpose
// TwPageTitle and TimeWarpPageRenderNotifier send PushRouteInfo after render.
#endregion

#region Design
// There is no bUnit host. The test sets the injected members and calls OnAfterRenderAsync.
// TwPageTitle sends only on the first render. The notifier sends on every render.
#endregion

namespace RouteRender_;

public class RouteRender_Should
{
  public async Task TwPageTitle_Pushes_Route_Info_On_The_First_Render_Only()
  {
    RecordingSender recordingSender = new();
    RouteState routeState = new(recordingSender);
    IStore store = A.Fake<IStore>();
    A.CallTo(() => store.GetState<RouteState>()).Returns(routeState);

    TwPageTitle twPageTitle = new();
    SetNonPublic(twPageTitle, "Store", store);

    await InvokeAfterRender(twPageTitle, firstRender: true);
    await InvokeAfterRender(twPageTitle, firstRender: false);

    recordingSender.Sent.Count.ShouldBe(1);
    recordingSender.Sent[0].ShouldBeOfType<RouteState.PushRouteInfoActionSet.Action>();
  }

  public async Task TimeWarpPageRenderNotifier_Pushes_Route_Info_On_Every_Render()
  {
    RecordingSender recordingSender = new();
    TimeWarpPageRenderNotifier timeWarpPageRenderNotifier = new();
    SetNonPublic(timeWarpPageRenderNotifier, "Sender", recordingSender);

    await InvokeAfterRender(timeWarpPageRenderNotifier, firstRender: true);
    await InvokeAfterRender(timeWarpPageRenderNotifier, firstRender: false);

    recordingSender.Sent.Count.ShouldBe(2);
    recordingSender.Sent.ShouldAllBe(sent => sent is RouteState.PushRouteInfoActionSet.Action);
  }

  private static async Task InvokeAfterRender(object component, bool firstRender)
  {
    MethodInfo? methodInfo = null;
    for (Type? type = component.GetType(); type != null && methodInfo is null; type = type.BaseType)
    {
      methodInfo = type.GetMethod
      (
        "OnAfterRenderAsync",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
        binder: null,
        types: [typeof(bool)],
        modifiers: null
      );
    }

    Task task = (Task)methodInfo!.Invoke(component, [firstRender])!;
    await task;
  }

  private static void SetNonPublic(object target, string propertyName, object value)
  {
    for (Type? type = target.GetType(); type != null; type = type.BaseType)
    {
      PropertyInfo? propertyInfo = type.GetProperty
      (
        propertyName,
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly
      );
      if (propertyInfo is null)
      {
        continue;
      }

      propertyInfo.SetValue(target, value);
      return;
    }

    throw new InvalidOperationException($"Property {propertyName} was not found on {target.GetType().FullName}.");
  }

  private sealed class RecordingSender : ISender<ClientPipeline>
  {
    public List<object> Sent { get; } = [];

    public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
      Sent.Add(request);
      return ValueTask.FromResult(default(TResponse)!);
    }

    public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
    {
      Sent.Add(request!);
      return ValueTask.CompletedTask;
    }

    public ValueTask<object?> Send(object request, CancellationToken cancellationToken = default)
    {
      Sent.Add(request);
      return ValueTask.FromResult<object?>(null);
    }


  }
}
