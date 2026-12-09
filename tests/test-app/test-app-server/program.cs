#region Purpose
// Test.App.Server entry point: hosts the test app in Server, WebAssembly and Auto render modes plus the weather API.
#endregion

#region Design
// Reuses Client.Program.ConfigureServices so server-rendered pages get the same store, then registers the
// ServerPipeline mediator with AddGeneratedMediator. Generated extensions are internal to each host, so the
// client's extension is not in scope here. The weather endpoint passes the Days query value to the handler;
// Days defaults to 5 so a plain api/weather request still works. The throw-server-side-exception endpoint
// throws InvalidOperationException with the query message. App is fully qualified: inside Test.App.Server the
// bare name App binds to the Test.App namespace before any global using.

// Add services to the container.
// Server-scoped pipeline: only handlers/behaviors marked ServerPipeline. The client store
// pipeline was already registered above by Client.Program.ConfigureServices as ISender<ClientPipeline>.
// AddGeneratedMediator is internal to this assembly (TimeWarp.Mediator 15), so the
// client's copy is not visible and the call is not ambiguous. The client's MediatorManifest
// is internal too, so this log lists the server pipeline only.
// Configure the HTTP request pipeline.
// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
// app.UseHttpsRedirection();
#endregion

namespace Test.App.Server;

internal class Program
{
  private static void Main(string[] args)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);

    webApplicationBuilder.Services.AddRazorComponents()
        .AddInteractiveServerComponents()
        .AddInteractiveWebAssemblyComponents();

    Client.Program.ConfigureServices(webApplicationBuilder.Services, webApplicationBuilder.Configuration);

    webApplicationBuilder.Services.AddGeneratedMediator<ServerPipeline>();

    webApplicationBuilder.Logging.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Debug);

    WebApplication webApplication = webApplicationBuilder.Build();

    ILogger<Program> logger = webApplication.Services.GetRequiredService<ILoggerFactory>().CreateLogger<Program>();
    webApplicationBuilder.Services.LogTimeWarpStateMiddleware(logger, MediatorManifest.Json);

    if (!webApplication.Environment.IsDevelopment())
    {
      webApplication.UseExceptionHandler("/Error", createScopeForErrors: true);
      webApplication.UseHsts();
    }


    webApplication.MapStaticAssets();
    webApplication.UseAntiforgery();

    webApplication.MapRazorComponents<Test.App.Components.App>()
        .AddInteractiveServerRenderMode()
        .AddInteractiveWebAssemblyRenderMode()
        .AddAdditionalAssemblies(typeof(Test.App.Client.AssemblyMarker).Assembly);

    webApplication.MapGet
    (
      GetWeatherForecasts.Query.RouteTemplate,
      async (ISender<ServerPipeline> sender, CancellationToken cancellationToken, int days = 5) =>
        Results.Ok(await sender.Send(new GetWeatherForecastsRequest { Days = days }, cancellationToken))
    );

    webApplication.MapGet
    (
      ThrowServerSideExceptionRequest.RouteTemplate,
      (HttpContext httpContext) =>
      {
        string sampleProperty = httpContext.Request.Query[nameof(ThrowServerSideExceptionRequest.SampleProperty)].ToString();
        string message = string.IsNullOrEmpty(sampleProperty) ? "Server-side exception" : sampleProperty;
        throw new InvalidOperationException(message);
      }
    );

    webApplication.Run();

  }
}
