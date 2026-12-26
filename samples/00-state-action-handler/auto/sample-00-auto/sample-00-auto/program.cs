#region Purpose
// Server host for the Auto render mode sample (interactive Server and WebAssembly).
#endregion

#region Design
// Registers Razor components with both interactive render modes and calls the client
// Program.ConfigureServices so server-rendered components get the same TimeWarp.State services. Maps App
// with the client assembly added so its pages are routable.

// Add services to the container.
// <=== Add this line.
// Configure the HTTP request pipeline.
#endregion

namespace Sample00Auto;

public class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);

        webApplicationBuilder.Services.AddRazorComponents()
            .AddInteractiveServerComponents()
            .AddInteractiveWebAssemblyComponents();

        Sample00Auto.Client.Program.ConfigureServices(webApplicationBuilder.Services);

        WebApplication webApplication = webApplicationBuilder.Build();

        if (!webApplication.Environment.IsDevelopment())
        {
            webApplication.UseExceptionHandler("/Error");
            webApplication.UseHsts();
        }

        webApplication.UseHttpsRedirection();
        StaticWebAssetsLoader.UseStaticWebAssets(webApplication.Environment, webApplication.Configuration);
        webApplication.MapStaticAssets();
        webApplication.UseAntiforgery();

        webApplication.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies(typeof(Client.Program).Assembly);

        webApplication.Run();
    }
}
