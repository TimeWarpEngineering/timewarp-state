#region Purpose
// Entry point for the WebAssembly sample.
#endregion

#region Design
// Adds the App and HeadOutlet root components, then AddGeneratedMediator<ClientPipeline>() and
// AddTimeWarpState() with default options, then AddTimeWarpStateBlazor() for components and render subscriptions.

// AddGeneratedMediator<ClientPipeline>() is emitted by the TimeWarp.Mediator.Generators source
// generator into this host assembly, scoped to the client pipeline (see mediator-scope.cs).
#endregion

namespace Sample00Wasm;

public class Program
{
  public static async Task Main(string[] args)
  {
    var webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    webAssemblyHostBuilder.RootComponents.Add<App>("#app");
    webAssemblyHostBuilder.RootComponents.Add<HeadOutlet>("head::after");

    webAssemblyHostBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    webAssemblyHostBuilder.Services.AddTimeWarpState();
    webAssemblyHostBuilder.Services.AddTimeWarpStateBlazor();

    await webAssemblyHostBuilder.Build().RunAsync();
  }
}
