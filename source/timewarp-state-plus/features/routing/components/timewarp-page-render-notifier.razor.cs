#region Purpose
// Component that sends RouteState.PushRouteInfo after every render so the route stack and page title stay current.
#endregion

#region Design
// A convenience alternative to sending PushRouteInfo from each page's OnAfterRenderAsync, which is recommended
// because it fires less often. The required Nonce parameter forces a re-render on every page render.

// A component that Sends RouteState.PushRouteInfo.Action for every OnAfterRenderAsync.
// Recommended: It is recommended to call
// await Sender.Send(new RouteState.PushRouteInfo.Action());
// in the OnAfterRenderAsync method of the consuming page component.
// This reduces the number of times this action is fired, improving performance.
// If you implement the recommended approach, you do not need to include this TimeWarpPageRenderNotifier component.
// This component uses a nonce to ensure the component is always re-rendered.
// <TimeWarpPageRenderNotifier @rendermode=InteractiveAuto Nonce=@Guid.NewGuid() />
#endregion

namespace TimeWarp.Features.Routing;

public class TimeWarpPageRenderNotifier : ComponentBase
{
  [Inject] private ISender<ClientPipeline> Sender { get; set; } = null!;
    
  [Parameter, EditorRequired] public Guid? Nonce { get; set; }

  protected override async Task OnAfterRenderAsync(bool firstRender)
  {
    await base.OnAfterRenderAsync(firstRender);
    await Sender.Send(new RouteState.PushRouteInfoActionSet.Action());
  }
}
