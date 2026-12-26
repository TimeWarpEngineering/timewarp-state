#region Purpose
// Entry point for the Blazor Server sample.
#endregion

#region Design
// Registers interactive server components, AddGeneratedMediator<ClientPipeline>(), AddTimeWarpState() and AddTimeWarpStateBlazor(),
// then maps App with the interactive server render mode.

// Add services to the container.
// AddGeneratedMediator<ClientPipeline>() is emitted by the TimeWarp.Mediator.Generators source
// generator into this host assembly, scoped to the client pipeline (see mediator-scope.cs).
// Configure the HTTP request pipeline.
// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
#endregion

namespace Sample00Server;

public class Program
{
    public static void Main(string[] args)
    {
        var webApplicationBuilder = WebApplication.CreateBuilder(args);

        webApplicationBuilder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

        webApplicationBuilder.Services.AddTimeWarpState();
        webApplicationBuilder.Services.AddTimeWarpStateBlazor();

        var webApplication = webApplicationBuilder.Build();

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
            .AddInteractiveServerRenderMode();

        webApplication.Run();
    }
}
