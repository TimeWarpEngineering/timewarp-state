---
uid: TimeWarpState:Release.12.0.0-beta.22.md
title: Release 12.0.0-beta.22
---

## Release 12.0.0-beta.22

### TWA0023, TWA0053, and TWA0054 at their default severity (task 172)

The repository now builds with the TimeWarp.SourceGenerators type-stem, comment-region, and dated-text rules on.
XML documentation comments were removed from the packages; CS1591 stays off, so no doc comment is required.

Property names that consumers read keep their short form through the TWA0023 `[TypeStemIdentifier]` opt-out:
`CatalogActionAttribute.Visibility`, `ActionCatalogEntry.Visibility` (and its `visibility` constructor argument),
and `TimeWarpStateComponent.RenderReason`. The generated catalog code still passes `visibility:`.

**Breaking for named arguments only:** these parameters were renamed. Positional calls are unaffected.

- TimeWarp.State: `TimeWarpStateOptions.Validate(options)` is now `timeWarpStateOptions`.
- TimeWarp.State.Blazor: protected `HandleUnregisteredParameter(parameter)` is now `parameterValue`, and protected
  `RegisterRenderTrigger(propertySelector)` is now `expression`.
- TimeWarp.State.Plus: the `PersistentStatePostProcessor` constructor takes `sessionStorageService` and
  `localStorageService` (the second was `localSessionStorageService`). The `TimerState` constructor argument
  `multiTimerOptionsAccessor` is now `options`.
- TimeWarp.State.Policies: `ShouldBeSuccessful(result)` is now `testResult`, and `ShouldBeSuccessful(results)` is
  now `policyResults`.
- TimeWarp.State.DevTools.Export: `AddTimeWarpStateDevToolsExporter(builder)` is now `tracerProviderBuilder`,
  `AddTimeWarpStateDevToolsManifest(services)` is now `serviceCollection`, and
  `MapTimeWarpStateDevToolsClientConfig(app)` is now `webApplication`.
- TimeWarp.State.DevTools.Wasm: `DevToolsWasmExporter(handler)`, `DiscoverEndpointAsync(handler)`, and
  `ResolveEndpointAsync(handler)` are now `httpMessageHandler`. `AddTimeWarpStateDevToolsWasmExporterAsync(builder)`
  is now `webAssemblyHostBuilder`, and `AddTimeWarpStateDevToolsWasmExporter(services)` is now `serviceCollection`.
- TimeWarp.State.DevTools.Hosting: `AddTimeWarpStateDevTools(builder)` and `AddTimeWarpStateDevToolsProject(builder)`
  are now `distributedApplicationBuilder`. `WithTimeWarpStateDevTools(builder, devtools)` is now
  `(resourceBuilder, devtoolsResourceBuilder)`.

### Dependency servicing updates (task 174)

- Aspire.Hosting, Aspire.Hosting.AppHost, and Aspire.Hosting.Dotnet `17.0.0` → `17.0.1`.
  `TimeWarp.State.DevTools.Hosting` references Aspire.Hosting and Aspire.Hosting.Dotnet, so its floor moves too.
- Microsoft.AspNetCore.Components.Web, Microsoft.AspNetCore.Components.WebAssembly (and .DevServer, .Server),
  Microsoft.AspNetCore.Mvc.Testing, Microsoft.AspNetCore.TestHost, Microsoft.Extensions.DependencyInjection,
  Microsoft.Extensions.Logging.Configuration, and System.Security.Cryptography.Pkcs `11.0.0` → `11.0.1`.
  `TimeWarp.State.Blazor` and `TimeWarp.State.DevTools.Wasm` raise their floors to `11.0.1`.
- Test-only pins: Microsoft.NET.Test.Sdk `18.12.0` → `18.13.0`, Microsoft.Playwright.MSTest.v4 `1.65.1` → `1.65.2`.
