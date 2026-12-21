#region Purpose
// Test.App.Client entry point and the shared service setup also used by the server host.
#endregion

#region Design
// ConfigureServices is public so Test.App.Server can register the same client services for server rendering. It calls
// AddGeneratedMediator<ClientPipeline>() only, so an unscoped ISender injection fails fast. It turns on
// CaptureRenderCaller, calls AddTimeWarpStateBlazor, registers the action catalog and JavaScript dispatch for
// IncrementCount, and an HttpClient for localhost:7011. The culture is fixed to en-US with ISO date patterns so tests
// see stable formatting.

// AddGeneratedMediator<ClientPipeline>() is emitted by the TimeWarp.Mediator.Generators source
// generator into this host assembly. It registers ISender<ClientPipeline>/IPublisher<ClientPipeline>
// plus the client-scoped handlers of this app, TimeWarp.State and TimeWarp.State.Plus. Pipeline
// behaviors are declared at compile time via [assembly: MediatorBehavior] (see mediator-behaviors.cs).
// The unscoped AddGeneratedMediator() is intentionally not called so an accidental ISender
// injection fails fast.
// JavaScriptInteropPage dispatches this action from Test.App.Client.lib.module.js.
#endregion

namespace Test.App.Client;

public class Program
{
  private static async Task Main(string[] args)
  {
    var webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
    webAssemblyHostBuilder.Logging.AddConfiguration(webAssemblyHostBuilder.Configuration.GetSection("Logging"));
    SetIsoCulture();
    ConfigureServices(webAssemblyHostBuilder.Services, webAssemblyHostBuilder.Configuration);

    WebAssemblyHost webAssemblyHost = webAssemblyHostBuilder.Build();
    ILogger<Program> logger = webAssemblyHost.Services.GetRequiredService<ILoggerFactory>().CreateLogger<Program>();
    logger.LogInformation("Starting up Client...");
    webAssemblyHostBuilder.Services.LogTimeWarpStateMiddleware(logger, TimeWarp.Mediator.Generated.MediatorManifest.Json);

    await webAssemblyHost.RunAsync();
  }
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.AddLogging();
    serviceCollection.AddBlazoredSessionStorage();
    serviceCollection.AddBlazoredLocalStorage();

    serviceCollection.AddGeneratedMediator<ClientPipeline>();

    serviceCollection.AddTimeWarpState
    (
      timeWarpStateOptions =>
      {
        timeWarpStateOptions.CaptureRenderCaller = true;
        timeWarpStateOptions.Assemblies =
          new[]
          {
                typeof(Test.App.Client.AssemblyMarker).GetTypeInfo().Assembly,
		            typeof(TimeWarp.State.Plus.AssemblyMarker).GetTypeInfo().Assembly
          };
      }
    );
    serviceCollection.AddTimeWarpStateBlazor();
    serviceCollection.AddActionCatalog(typeof(Test.App.Client.AssemblyMarker).Assembly);
    serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<Test.App.Client.Features.Counter.CounterState.IncrementCountActionSet.Action>());
    serviceCollection.AddTimeWarpStatePersistence();
    serviceCollection.AddSingleton(serviceCollection);
    serviceCollection.AddTimeWarpStateRouting();

    bool useHttp = configuration.GetValue<bool>("UseHttp");
    string protocol = useHttp ? "http" : "https";
    string baseUrl = $"{protocol}://localhost:7011";

    serviceCollection.AddScoped(serviceProvider =>
      new HttpClient
      {
        BaseAddress = new Uri(baseUrl)
      });
  }

  private static void SetIsoCulture()
  {
    var cultureInfo =
      new CultureInfo("en-US")
      {
        DateTimeFormat =
        {
          ShortDatePattern = "yyyy-MM-dd", LongDatePattern = "yyyy-MM-ddTHH:mm:ss"
        }
      };

    CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
    CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
  }
}
