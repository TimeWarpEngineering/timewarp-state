# RR-consumers-02 by grok-4.7 (reviewer-grok)

RR-consumers-02 Uphold
Both hosts serve the interactive page through `UseStaticFiles()` only: server `program.cs:42`, auto `program.cs:38`. Both `App.razor` files load `_framework/blazor.web.js`. Every launch profile sets `ASPNETCORE_ENVIRONMENT` to Development, so `dotnet run` with that profile is unaffected. Outside Development the SDK does not attach the static-web-asset provider, and `UseStaticFiles` looks in `wwwroot`, where that script is not. Sample 04's Design region and the DevTools host describe that 404 and call `StaticWebAssetsLoader.UseStaticWebAssets` plus `MapStaticAssets`. The tutorials paste the same `UseStaticFiles()` line (server `:112`, auto `:156`).

I did not repeat the HTTP measurement. The Development 200 / Production 404 table matches that code. Task 172 records the same missing script and a Loading page, under `dotnet run --no-build` rather than an explicit Production start. The auto host was read, not run; its pipeline has the same gap. A published folder was not measured, which the finding already says. The remedy, copy sample 04 into both hosts and both tutorials, matches the code that already avoids the 404.


Status: complete
