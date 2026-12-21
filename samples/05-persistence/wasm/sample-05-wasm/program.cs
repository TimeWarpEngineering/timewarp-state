#region Purpose
// Blazor WebAssembly host that persists one state to session storage and another to local storage.
#endregion

#region Design
// Which browser API a state uses is PersistentStateMethod. Which implementation is registered is
// Blazored: AddBlazoredSessionStorage versus AddBlazoredLocalStorage.
// AddTimeWarpStatePersistence registers PersistenceService. Storage services are optional on that
// service. This host registers both because the two states use both stores.
// Save and load share TimeWarpStateOptions.JsonSerializerOptions. The enum converter is added
// there so accent values round-trip as names.
// AddTimeWarpStateBlazor registers render subscriptions.
// AddGeneratedMediator is emitted into this assembly. There is no reflection AddMediator call.

// Session storage is per tab and dies with the tab. Local storage stays on this origin
// until script or the user clears it. Both are readable by any script on the origin.
// Do not put credentials or tokens in either one.
#endregion

namespace Sample05Wasm;

public class Program
{
  public static async Task Main(string[] args)
  {
    WebAssemblyHostBuilder webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    webAssemblyHostBuilder.RootComponents.Add<App>("#app");
    webAssemblyHostBuilder.RootComponents.Add<HeadOutlet>("head::after");

    webAssemblyHostBuilder.Services.AddBlazoredSessionStorage();
    webAssemblyHostBuilder.Services.AddBlazoredLocalStorage();

    webAssemblyHostBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    webAssemblyHostBuilder.Services.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
      }
    );
    webAssemblyHostBuilder.Services.AddTimeWarpStateBlazor();

    webAssemblyHostBuilder.Services.AddTimeWarpStatePersistence();

    await webAssemblyHostBuilder.Build().RunAsync();
  }
}
