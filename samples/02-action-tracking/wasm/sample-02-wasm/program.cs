#region Purpose
// Entry point for the action-tracking sample.
#endregion

#region Design
// Registers an HttpClient for the host base address and AddGeneratedMediator<ClientPipeline>(). The
// ActiveActionBehavior comes from mediator-behaviors.cs. AddTimeWarpState scans this assembly and the
// TimeWarp.State.Plus assembly. AddTimeWarpStateBlazor registers render subscriptions.

// AddGeneratedMediator<ClientPipeline>() is emitted by the TimeWarp.Mediator.Generators source
// generator into this host assembly. Pipeline behaviors are declared at compile time via
// [assembly: MediatorBehavior] (see mediator-behaviors.cs).
#endregion

namespace Sample02Wasm;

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

    webAssemblyHostBuilder.Services.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.Assemblies = new[]
        {
          typeof(Program).Assembly,
          typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
        };
      }
    );
    webAssemblyHostBuilder.Services.AddTimeWarpStateBlazor();
    webAssemblyHostBuilder.Services.AddTimeWarpStateRouting();

    await webAssemblyHostBuilder.Build().RunAsync();
  }
}
