#region Purpose
// TwPageTitle records changes to either part of the browser snapshot.
#endregion

#region Design
// Inject the browser doubles and exercise the render callback without a bUnit host.
#endregion

namespace RouteRender_;

using static PushRouteInfo_.PushRouteInfo_Should;

public class RouteRender_Should
{
  public async Task TwPageTitle_Records_Only_Changed_Addresses_Or_Titles()
  {
    RecordingSender recordingSender = new();
    MutableNavigationManager mutableNavigationManager = new();
    TitleJsRuntime titleJsRuntime = new(mutableNavigationManager) { Title = "First" };
    TwPageTitle twPageTitle = new();
    SetNonPublic(twPageTitle, "Sender", recordingSender);
    SetNonPublic(twPageTitle, "NavigationManager", mutableNavigationManager);
    SetNonPublic(twPageTitle, "JsRuntime", titleJsRuntime);

    await InvokeAfterRender(twPageTitle, firstRender: true);
    await InvokeAfterRender(twPageTitle, firstRender: false);
    recordingSender.Sent.Count.ShouldBe(1);

    titleJsRuntime.Title = "Late title";
    await InvokeAfterRender(twPageTitle, firstRender: false);
    recordingSender.Sent.Count.ShouldBe(2);

    mutableNavigationManager.SetUri("http://localhost/?id=2");
    await InvokeAfterRender(twPageTitle, firstRender: false);
    recordingSender.Sent.Count.ShouldBe(3);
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
