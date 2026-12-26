# RR-plus-17 by grok-4.7 (reviewer-grok)

RR-plus-17 Revise
Corrected claim: Opportunity. Delete the unused pieces below. Leave `download-file.js`, `theme/`, and the feature-flag absence test.
`source/timewarp-state-plus/wwwroot/js/download-file.js` is a static import of timewarp-dev-tools-app at `web.spa.lib.module.ts:28` (`/_content/TimeWarp.State.Plus/js/download-file.js`). The packaging test requires the asset. Architecture's `DownloadFileFromStreamFunction` has no C# caller; the script is still loaded.
`features/theme/` stays. Backlog task 110 says to finish `ThemeState` (persist, toggle, apply). The test app is the current caller (`CustomInputExamplePage.razor`). Current architecture master has no `ThemeState` reference.
`feature-flag-state-absence-tests.cs` asserts `FeatureFlagState` stays out of the Plus assembly. That is the lock on the removal.
These are unused. `features/timers/`: no host outside this repo's timer tests references `TimerState`; task 110 lists it as unused and plans nothing for it. It is a documented feature, so deletion is a disposition choice. `TimeWarpPageRenderNotifier` is used by the test app's `Routes.razor:10` and by `route-render-tests.cs`. Its comment says to send `PushRouteInfo` from the page instead. Delete it after the route-recording fix. `ITimeWarpCacheableState` is implemented only by `TimeWarpCacheableState`, and no other file names it. `AssemblyInfo`'s private `AssemblyCompanyAssemblyCompanyAttribute` (`assembly-extensions.cs:33`) has no reader; `Company` reads the attribute itself. `RouteState.Initialize(Stack)` (`route-state.cs:57-65`) is internal, test-only, and `Push` during top-first enumeration reverses the stack; the clone tests and the go-back repro are the callers. `go-back-repro-tests.cs` is marked a temporary repro; `Leave_Clamps_To_The_Root_When_The_Amount_Exceeds_The_Stack` covers the oversize `GoBack`. Both `convention-tests.cs` files are Fixie template samples and say they do not test this product. `timewarp-state-policies.csproj:7` repeats `GeneratePackageOnBuild` from `source/Directory.Build.props:20`.


Status: complete
