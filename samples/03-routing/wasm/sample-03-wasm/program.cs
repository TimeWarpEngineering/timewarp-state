#region Purpose
// Entry point for the routing sample.
#endregion

#region Design
// Registers an HttpClient, AddGeneratedMediator<ClientPipeline>(), AddTimeWarpState(),
// AddTimeWarpStateBlazor(), and AddTimeWarpStateRouting().

// AddGeneratedMediator<ClientPipeline>() is emitted by the TimeWarp.Mediator.Generators source
// generator into this host assembly, scoped to the client pipeline (see mediator-scope.cs).
#endregion

namespace Sample03Wasm;

public class Program
{
  public static async Task Main(string[] args)
  {
    var webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    webAssemblyHostBuilder.RootComponents.Add<App>("#app");
    webAssemblyHostBuilder.RootComponents.Add<HeadOutlet>("head::after");

    webAssemblyHostBuilder.Services.AddScoped
    (
      serviceProvider => new HttpClient { BaseAddress = new Uri(webAssemblyHostBuilder.HostEnvironment.BaseAddress) }
    );
    
    webAssemblyHostBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    webAssemblyHostBuilder.Services.AddTimeWarpState();
    webAssemblyHostBuilder.Services.AddTimeWarpStateBlazor();
    
    webAssemblyHostBuilder.Services.AddTimeWarpStateRouting();

    await webAssemblyHostBuilder.Build().RunAsync();
  }
}
