#region Purpose
// Blazor WebAssembly host for the TimeWarpStateComponent render-control sample.
#endregion

#region Design
// CaptureRenderCaller is off by default so ShouldRender, SetParametersAsync, and StateHasChanged
// skip StackTrace. This host turns it on because the page prints ShouldRenderWasCalledBy.
// AddTimeWarpStateBlazor registers render subscriptions.
// AddGeneratedMediator is emitted into this assembly. There is no reflection AddMediator call.

// Diagnostic pages read Class.Method from ShouldRenderWasCalledBy.
// A production host leaves this false.
#endregion

namespace Sample06Wasm;

public class Program
{
  public static async Task Main(string[] args)
  {
    WebAssemblyHostBuilder webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    webAssemblyHostBuilder.RootComponents.Add<App>("#app");
    webAssemblyHostBuilder.RootComponents.Add<HeadOutlet>("head::after");

    webAssemblyHostBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    webAssemblyHostBuilder.Services.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.CaptureRenderCaller = true;
      }
    );
    webAssemblyHostBuilder.Services.AddTimeWarpStateBlazor();

    await webAssemblyHostBuilder.Build().RunAsync();
  }
}
