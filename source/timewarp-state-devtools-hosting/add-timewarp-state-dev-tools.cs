#region Purpose
// Adds the packaged DevTools inspector to an Aspire AppHost and points an inspected app at it.
#endregion

#region Design
// TimeWarp.State.DevTools.App is a framework-dependent package with no runtime identifier.
// Its tools/ folder is the publish output. Package targets stamp AssemblyMetadata
// timewarpstatedevtoolspath onto the AppHost. AddExecutable starts that dll with the .NET host:
// DOTNET_HOST_PATH, otherwise the running muxer when this process is dotnet or dotnet.exe,
// otherwise DOTNET_ROOT/dotnet (dotnet.exe on Windows), otherwise the name "dotnet".
// An apphost or IDE launch does not put that muxer on PATH. Per-RID packages were rejected.
// ASPNETCORE_HTTP_PORTS receives the http endpoint port. The endpoint name stays http.
// The packaged tools/ folder has no launch profile, so the executable would otherwise start as
// Production and ingest CORS would stay off. In run mode the executable gets
// ASPNETCORE_ENVIRONMENT=Development. Publish mode does not set that variable.
// WithTimeWarpStateDevTools sets TIMEWARP_STATE_DEVTOOLS_ENDPOINT and waits for the inspector
// in run mode. It also adds the inspected resource's http and https endpoints to one
// TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS callback, so a later inspected app does not replace
// the first app's origins. In publish mode it returns the inspected resource unchanged.
// ExcludeFromManifest keeps the inspector resource itself out of the manifest, so publish
// output has no reference to it.
// A missing inspector file is an error in run mode and is ignored in publish mode.
// IResourceBuilder<T> is invariant, so WaitFor rewraps the inspector as IResource.
// AddTimeWarpStateDevToolsProject is the inner-loop switch: the caller passes a csproj path.
// There is no parent-folder walk and no TIMEWARP_STATE_DEVTOOLS_PROJECT override.
// It calls AddDotnetProject from Aspire.Hosting.Dotnet. Aspire 17 made AddProject(name, path)
// obsolete, so the switch returns a DotnetProjectResource builder.

// Environment variable that carries the DevTools origin to the inspected app. Must equal
// TimeWarpStateDevToolsExport.EndpointEnvironmentVariable; a test asserts the match.
// Default Aspire resource name.
// Assembly metadata key whose value is the full path of TimeWarp.State.DevTools.dll
// inside the restored TimeWarp.State.DevTools.App package.
// Fallback command name when ResolveAppLaunchCommand() finds no host path.
// Environment variable set to DevelopmentEnvironmentName on the packaged
// inspector in run mode. The published tools folder has no launch profile.
// Comma-separated browser origins allowed to call the inspector ingest route.
// Must equal DevToolsIngestCors.OriginsEnvironmentVariable. A test asserts the match.
// Resolves the host from an explicit dotnetHostPath, then
// processPath when that file is the muxer, then dotnetRoot.
// Adds the packaged DevTools inspector as an executable resource, declares its HTTP endpoint,
// and labels that endpoint on the dashboard. In run mode the executable's
// TimeWarpStateDevToolsHosting.AspNetCoreEnvironmentVariable is
// TimeWarpStateDevToolsHosting.DevelopmentEnvironmentName. The resource is
// omitted from publish output.
// The distributed application builder.
// Resource name. Defaults to TimeWarpStateDevToolsHosting.DefaultResourceName.
// The DevTools executable resource.
// The package targets did not stamp the inspector path.
// Adds the DevTools inspector project at projectPath. Inner-loop switch for
// work on the inspector. The path is explicit. Nothing walks parent folders.
// Full or relative path of the inspector csproj.
// The DevTools project resource.
// projectPath is not a file.
// Publishes the DevTools origin to builder and waits for DevTools to start.
// The inspected app reads TimeWarpStateDevToolsHosting.EndpointEnvironmentVariable
// and calls AddTimeWarpStateDevToolsExporter. The inspector receives
// TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable from the inspected
// resource's http and https endpoints. Each call adds to the same origin list.
// In publish mode the inspected resource is returned unchanged, so publish output
// does not reference the inspector.
// Inspected resource type.
// DevTools resource type. The packaged app is an executable; the project switch is a project.
// The inspected resource.
// The resource from AddTimeWarpStateDevTools or AddTimeWarpStateDevToolsProject.
// The inspected resource builder.
#endregion

namespace TimeWarp.State.DevTools.Hosting;

public static class TimeWarpStateDevToolsHosting
{
  public const string EndpointEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_ENDPOINT";

  public const string DefaultResourceName = "timewarp-devtools";

  public const string UiEndpointName = "http";

  public const string DashboardLinkText = "TimeWarp DevTools";

  public const string AppPathMetadataKey = "timewarpstatedevtoolspath";

  public const string AppAssemblyFileName = "TimeWarp.State.DevTools.dll";

  public const string AppLaunchCommand = "dotnet";

  public const string HttpPortsEnvironmentVariable = "ASPNETCORE_HTTP_PORTS";

  public const string AspNetCoreEnvironmentVariable = "ASPNETCORE_ENVIRONMENT";

  public const string DevelopmentEnvironmentName = "Development";

  public const string CorsOriginsEnvironmentVariable = "TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS";

  internal static string ResolveAppLaunchCommand()
  {
    return ResolveAppLaunchCommand
    (
      Environment.GetEnvironmentVariable("DOTNET_HOST_PATH"),
      Environment.ProcessPath,
      Environment.GetEnvironmentVariable("DOTNET_ROOT")
    );
  }

  internal static string ResolveAppLaunchCommand
  (
    string? dotnetHostPath,
    string? processPath,
    string? dotnetRoot
  )
  {
    if (!string.IsNullOrWhiteSpace(dotnetHostPath))
    {
      return dotnetHostPath.Trim();
    }

    if (IsDotNetMuxer(processPath))
    {
      return processPath!;
    }

    if (!string.IsNullOrWhiteSpace(dotnetRoot))
    {
      string hostFileName = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
      return Path.Combine(dotnetRoot.Trim(), hostFileName);
    }

    return AppLaunchCommand;
  }

  private static bool IsDotNetMuxer(string? processPath)
  {
    if (string.IsNullOrWhiteSpace(processPath))
    {
      return false;
    }

    string fileName = Path.GetFileName(processPath);
    return fileName.Equals("dotnet", StringComparison.OrdinalIgnoreCase)
      || fileName.Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase);
  }
}

public static class TimeWarpStateDevToolsHostingExtensions
{
  [MethodImpl(MethodImplOptions.NoInlining)]
  public static IResourceBuilder<ExecutableResource> AddTimeWarpStateDevTools
  (
    this IDistributedApplicationBuilder distributedApplicationBuilder,
    string name = TimeWarpStateDevToolsHosting.DefaultResourceName
  )
  {
    ArgumentNullException.ThrowIfNull(distributedApplicationBuilder);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);

    string? appPath = ReadAppPath(Assembly.GetEntryAssembly())
      ?? ReadAppPath(Assembly.GetCallingAssembly());
    bool publishMode = distributedApplicationBuilder.ExecutionContext.IsPublishMode;
    if (string.IsNullOrWhiteSpace(appPath) || (!publishMode && !File.Exists(appPath)))
    {
      throw new InvalidOperationException
      (
        "TimeWarp DevTools inspector path is not set. Reference TimeWarp.State.DevTools.Hosting " +
        "from an Aspire AppHost so TimeWarp.State.DevTools.App can stamp " +
        $"{TimeWarpStateDevToolsHosting.AppPathMetadataKey}. For inner-loop work on the inspector, " +
        "call AddTimeWarpStateDevToolsProject with the csproj path." +
        (string.IsNullOrWhiteSpace(appPath) ? "" : $" Missing file: '{appPath}'.")
      );
    }

    string? appDirectory = Path.GetDirectoryName(appPath);
    if (string.IsNullOrWhiteSpace(appDirectory))
    {
      throw new InvalidOperationException($"Inspector path has no directory: '{appPath}'.");
    }

    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder
      .AddExecutable
      (
        name,
        TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand(),
        appDirectory,
        appPath
      )
      .WithHttpEndpoint
      (
        name: TimeWarpStateDevToolsHosting.UiEndpointName,
        env: TimeWarpStateDevToolsHosting.HttpPortsEnvironmentVariable
      )
      .LabelDevToolsUi();

    if (!publishMode)
    {
      resourceBuilder.WithEnvironment
      (
        TimeWarpStateDevToolsHosting.AspNetCoreEnvironmentVariable,
        TimeWarpStateDevToolsHosting.DevelopmentEnvironmentName
      );
    }

    return resourceBuilder;
  }

  public static IResourceBuilder<DotnetProjectResource> AddTimeWarpStateDevToolsProject
  (
    this IDistributedApplicationBuilder distributedApplicationBuilder,
    string projectPath,
    string name = TimeWarpStateDevToolsHosting.DefaultResourceName
  )
  {
    ArgumentNullException.ThrowIfNull(distributedApplicationBuilder);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

    string fullPath = Path.GetFullPath(projectPath);
    if (!File.Exists(fullPath))
    {
      throw new InvalidOperationException($"DevTools project does not exist: '{fullPath}'.");
    }

    return distributedApplicationBuilder
      .AddDotnetProject(name, fullPath)
      .WithHttpEndpoint(name: TimeWarpStateDevToolsHosting.UiEndpointName)
      .LabelDevToolsUi();
  }

  public static IResourceBuilder<T> WithTimeWarpStateDevTools<T, TDevTools>
  (
    this IResourceBuilder<T> resourceBuilder,
    IResourceBuilder<TDevTools> devtoolsResourceBuilder
  )
    where T : IResourceWithEnvironment, IResourceWithWaitSupport
    where TDevTools : IResourceWithEndpoints, IResourceWithEnvironment
  {
    ArgumentNullException.ThrowIfNull(resourceBuilder);
    ArgumentNullException.ThrowIfNull(devtoolsResourceBuilder);

    if (resourceBuilder.ApplicationBuilder.ExecutionContext.IsPublishMode)
    {
      return resourceBuilder;
    }

    PublishClientOrigins(resourceBuilder, devtoolsResourceBuilder);

    IResource devtoolsResource = devtoolsResourceBuilder.Resource;
    IResourceBuilder<IResource> dependencyResourceBuilder = resourceBuilder.ApplicationBuilder.CreateResourceBuilder(devtoolsResource);

    return resourceBuilder
      .WithEnvironment
      (
        TimeWarpStateDevToolsHosting.EndpointEnvironmentVariable,
        devtoolsResourceBuilder.GetEndpoint(TimeWarpStateDevToolsHosting.UiEndpointName)
      )
      .WaitFor(dependencyResourceBuilder);
  }

  private static void PublishClientOrigins<T, TDevTools>
  (
    IResourceBuilder<T> resourceBuilder,
    IResourceBuilder<TDevTools> devtoolsResourceBuilder
  )
    where T : IResource
    where TDevTools : IResourceWithEnvironment
  {
    if (resourceBuilder.Resource is not IResourceWithEndpoints resourceWithEndpoints)
    {
      return;
    }

    List<EndpointReference> origins = [];
    EndpointReference endpointReference = new(resourceWithEndpoints, "https");
    EndpointReference httpEndpointReference = new(resourceWithEndpoints, "http");
    if (endpointReference.Exists)
    {
      origins.Add(endpointReference);
    }

    if (httpEndpointReference.Exists)
    {
      origins.Add(httpEndpointReference);
    }

    if (origins.Count == 0)
    {
      return;
    }

    CorsOriginsAnnotation corsOriginsAnnotation = devtoolsResourceBuilder.Resource.Annotations
      .OfType<CorsOriginsAnnotation>()
      .SingleOrDefault() ?? RegisterCorsOrigins(devtoolsResourceBuilder);
    corsOriginsAnnotation.Endpoints.AddRange(origins);
  }

  private static CorsOriginsAnnotation RegisterCorsOrigins<TDevTools>(IResourceBuilder<TDevTools> resourceBuilder)
    where TDevTools : IResourceWithEnvironment
  {
    CorsOriginsAnnotation corsOriginsAnnotation = new();
    resourceBuilder.WithAnnotation(corsOriginsAnnotation);
    resourceBuilder.WithEnvironment(environmentCallbackContext =>
    {
      CorsOriginsAnnotation collectedCorsOriginsAnnotation = environmentCallbackContext.Resource.Annotations
        .OfType<CorsOriginsAnnotation>()
        .Single();
      if (collectedCorsOriginsAnnotation.Endpoints.Count == 0)
      {
        return;
      }

      ReferenceExpressionBuilder referenceExpressionBuilder = new();
      for (int index = 0; index < collectedCorsOriginsAnnotation.Endpoints.Count; index++)
      {
        if (index > 0)
        {
          referenceExpressionBuilder.AppendLiteral(",");
        }

        referenceExpressionBuilder.AppendValueProvider(collectedCorsOriginsAnnotation.Endpoints[index]);
      }

      environmentCallbackContext.EnvironmentVariables[TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable] = referenceExpressionBuilder.Build();
    });
    return corsOriginsAnnotation;
  }

  private sealed class CorsOriginsAnnotation : IResourceAnnotation
  {
    public List<EndpointReference> Endpoints { get; } = [];
  }

  private static IResourceBuilder<T> LabelDevToolsUi<T>(this IResourceBuilder<T> resourceBuilder)
    where T : IResource
  {
    return resourceBuilder
      .WithUrlForEndpoint
      (
        TimeWarpStateDevToolsHosting.UiEndpointName,
        resourceUrlAnnotation => resourceUrlAnnotation.DisplayText = TimeWarpStateDevToolsHosting.DashboardLinkText
      )
      .ExcludeFromManifest();
  }

  private static string? ReadAppPath(Assembly? assembly)
  {
    if (assembly is null)
    {
      return null;
    }

    foreach (AssemblyMetadataAttribute assemblyMetadataAttribute in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
    {
      if (string.Equals(assemblyMetadataAttribute.Key, TimeWarpStateDevToolsHosting.AppPathMetadataKey, StringComparison.Ordinal)
        && !string.IsNullOrWhiteSpace(assemblyMetadataAttribute.Value))
      {
        return assemblyMetadataAttribute.Value;
      }
    }

    return null;
  }
}
