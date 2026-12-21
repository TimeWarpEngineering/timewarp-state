#region Purpose
// Proves AddTimeWarpStateDevTools starts the packaged inspector and labels the dashboard link.
#endregion

#region Design
// The builder is not started. The test assembly opts into the package targets, so the stamped
// path is the in-repo publish output under timewarp-state-devtools-app/tools. Nothing asserts a
// csproj path. URL and environment callbacks run against a seeded http endpoint so the dashboard
// text and TIMEWARP_STATE_DEVTOOLS_ENDPOINT are visible without the Aspire dashboard.
// AddTimeWarpStateDevToolsProject covers the explicit csproj switch.
// ResolveAppLaunchCommand is called with explicit inputs so the host order does not depend on
// this process. Publish mode is `--operation publish` on the builder.
// Run mode sets ASPNETCORE_ENVIRONMENT=Development. The ingest preflight is checked by launching
// the stamped tools dll with that value, the same shape AddExecutable uses. CORS origins from two
// inspected apps stay in one reference expression.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class AddTimeWarpStateDevTools_Should
{
  public static void RunThePackagedAssembly()
  {
    string path = StampedAppPath();
    Path.GetFileName(path).ShouldBe(TimeWarpStateDevToolsHosting.AppAssemblyFileName);
    path.Contains("timewarp-state-devtools-app", StringComparison.Ordinal).ShouldBeTrue();
    path.Contains($"{Path.DirectorySeparatorChar}tools{Path.DirectorySeparatorChar}", StringComparison.Ordinal).ShouldBeTrue();
    path.Contains("timewarp-state-devtools.csproj", StringComparison.Ordinal).ShouldBeFalse();
    File.Exists(path).ShouldBeTrue();

    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    resourceBuilder.Resource.Name.ShouldBe(TimeWarpStateDevToolsHosting.DefaultResourceName);
    resourceBuilder.Resource.Command.ShouldBe(TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand());
    resourceBuilder.Resource.WorkingDirectory.ShouldBe(Path.GetDirectoryName(path));
    resourceBuilder.Resource.Annotations.OfType<IProjectMetadata>().ShouldBeEmpty();
    resourceBuilder.Resource.IsExcludedFromPublish().ShouldBeTrue();

    TimeWarpStateDevToolsHosting.DefaultResourceName.ShouldBe("timewarp-devtools");
    TimeWarpStateDevToolsHosting.DashboardLinkText.ShouldBe("TimeWarp DevTools");

    EndpointAnnotation endpointAnnotation = HttpEndpoint(resourceBuilder.Resource);
    endpointAnnotation.UriScheme.ShouldBe("http");
    PropertyInfo? propertyInfo = typeof(EndpointAnnotation).GetProperty
    (
      "TargetPortEnvironmentVariable",
      BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
    );
    propertyInfo.ShouldNotBeNull();
    propertyInfo.GetValue(endpointAnnotation).ShouldBe(TimeWarpStateDevToolsHosting.HttpPortsEnvironmentVariable);
  }

  public static async Task RunThePackagedInspectorAsDevelopment()
  {
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    Dictionary<string, object> variables = await ApplyEnvironmentCallbacks(resourceBuilder.Resource);
    variables[TimeWarpStateDevToolsHosting.AspNetCoreEnvironmentVariable]
      .ShouldBe(TimeWarpStateDevToolsHosting.DevelopmentEnvironmentName);
  }

  public static async Task KeepCorsOriginsFromEveryInspectedApp()
  {
    string root = RepoPaths.Root();
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    string serverA = Path.Combine(root, "samples/04-telemetry/server/sample-04-server/sample-04-server.csproj");
    string serverB = Path.Combine
    (
      root,
      "samples/00-state-action-handler/server/sample-00-server/sample-00-server.csproj"
    );
    distributedApplicationBuilder.AddDotnetProject("frontend-a", serverA).WithTimeWarpStateDevTools(resourceBuilder);
    distributedApplicationBuilder.AddDotnetProject("frontend-b", serverB).WithTimeWarpStateDevTools(resourceBuilder);

    Dictionary<string, object> variables = await ApplyEnvironmentCallbacks(resourceBuilder.Resource);
    ReferenceExpression referenceExpression = variables[TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable]
      .ShouldBeOfType<ReferenceExpression>();
    List<string> names = [];
    foreach (IValueProvider valueProvider in referenceExpression.ValueProviders)
    {
      if (valueProvider is EndpointReference endpointReference)
      {
        names.Add(endpointReference.Resource.Name);
      }
    }

    names.ShouldContain("frontend-a");
    names.ShouldContain("frontend-b");
  }

  public static async Task AnswerTheIngestPreflightWhenLaunchedLikeTheExecutable()
  {
    string appPath = StampedAppPath();
    File.Exists(appPath).ShouldBeTrue();
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    Dictionary<string, object> variables = await ApplyEnvironmentCallbacks(resourceBuilder.Resource);
    string environmentName = variables[TimeWarpStateDevToolsHosting.AspNetCoreEnvironmentVariable]
      .ShouldBeOfType<string>();
    environmentName.ShouldBe(TimeWarpStateDevToolsHosting.DevelopmentEnvironmentName);

    const string origin = "http://localhost:5086";
    int port = FreePort();
    string? directory = Path.GetDirectoryName(appPath);
    directory.ShouldNotBeNullOrWhiteSpace();
    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(45));
    Task<CommandOutput> running = Shell.Builder(resourceBuilder.Resource.Command)
      .WithArguments(appPath)
      .WithWorkingDirectory(directory)
      .WithEnvironmentVariable(TimeWarpStateDevToolsHosting.AspNetCoreEnvironmentVariable, environmentName)
      .WithEnvironmentVariable(TimeWarpStateDevToolsHosting.HttpPortsEnvironmentVariable, port.ToString())
      .WithEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable, origin)
      .WithNoValidation()
      .CaptureAsync(cancellationTokenSource.Token);
    try
    {
      using HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(2) };
      HttpStatusCode? httpStatusCode = null;
      bool allowed = false;
      bool pageAllows = true;
      DateTime deadline = DateTime.UtcNow.AddSeconds(40);
      while (DateTime.UtcNow < deadline)
      {
        if (running.IsCompleted)
        {
          CommandOutput commandOutput = await running;
          throw new InvalidOperationException($"Inspector exited {commandOutput.ExitCode}. {commandOutput.Stderr}");
        }

        try
        {
          using HttpRequestMessage httpRequestMessage = new(HttpMethod.Options, $"http://127.0.0.1:{port}/ingest/spans");
          httpRequestMessage.Headers.TryAddWithoutValidation("Origin", origin);
          httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
          httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
          using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
          httpStatusCode = httpResponseMessage.StatusCode;
          allowed = httpResponseMessage.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values)
            && values.Contains(origin, StringComparer.Ordinal);
          if (httpStatusCode != HttpStatusCode.NoContent || !allowed)
          {
            await Task.Delay(250);
            continue;
          }

          using HttpRequestMessage pageHttpRequestMessage = new(HttpMethod.Get, $"http://127.0.0.1:{port}/");
          pageHttpRequestMessage.Headers.TryAddWithoutValidation("Origin", origin);
          using HttpResponseMessage pageResponseHttpResponseMessage = await httpClient.SendAsync(pageHttpRequestMessage);
          pageAllows = pageResponseHttpResponseMessage.Headers.Contains("Access-Control-Allow-Origin");
          break;
        }
        catch (HttpRequestException)
        {
          await Task.Delay(250);
        }
      }

      httpStatusCode.ShouldBe(HttpStatusCode.NoContent);
      allowed.ShouldBeTrue();
      pageAllows.ShouldBeFalse();
    }
    finally
    {
      await cancellationTokenSource.CancelAsync();
      try
      {
        await running;
      }
      catch (OperationCanceledException)
      {
      }
    }
  }

  public static async Task PassTheAssemblyPathToDotnet()
  {
    string path = StampedAppPath();
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    List<object> args = await ApplyArgumentCallbacks(resourceBuilder.Resource);
    args.OfType<string>().ShouldContain(path);
  }

  public static void IgnoreTheRetiredProjectPathVariable()
  {
    string? previous = Environment.GetEnvironmentVariable("TIMEWARP_STATE_DEVTOOLS_PROJECT");
    Environment.SetEnvironmentVariable("TIMEWARP_STATE_DEVTOOLS_PROJECT", "/tmp/does-not-exist.csproj");
    try
    {
      IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
      IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
      resourceBuilder.Resource.Command.ShouldBe(TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand());
      resourceBuilder.Resource.Annotations.OfType<IProjectMetadata>().ShouldBeEmpty();
    }
    finally
    {
      Environment.SetEnvironmentVariable("TIMEWARP_STATE_DEVTOOLS_PROJECT", previous);
    }
  }

  public static void NotExposeASourcePathLocator()
  {
    typeof(TimeWarpStateDevToolsHosting).Assembly
      .GetType("TimeWarp.State.DevTools.Hosting.DevToolsProjectLocator")
      .ShouldBeNull();
  }

  public static void AddTheInspectorProjectWhenThePathIsExplicit()
  {
    string project = Path.Combine(RepoPaths.Root(), "source", "timewarp-state-devtools", "timewarp-state-devtools.csproj");
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<DotnetProjectResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevToolsProject(project);
    resourceBuilder.Resource.GetProjectMetadata().ProjectPath.ShouldBe(Path.GetFullPath(project));
    HttpEndpoint(resourceBuilder.Resource).UriScheme.ShouldBe("http");
    resourceBuilder.Resource.IsExcludedFromPublish().ShouldBeTrue();
    resourceBuilder.Resource.Name.ShouldBe(TimeWarpStateDevToolsHosting.DefaultResourceName);
  }

  public static void UseACallerSuppliedResourceName()
  {
    const string resourceName = "custom-devtools";
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools(resourceName);
    resourceBuilder.Resource.Name.ShouldBe(resourceName);

    string project = Path.Combine
    (
      RepoPaths.Root(),
      "source",
      "timewarp-state-devtools",
      "timewarp-state-devtools.csproj"
    );
    const string projectResourceName = "custom-devtools-project";
    IResourceBuilder<DotnetProjectResource> projectResourceResourceBuilder =
      distributedApplicationBuilder.AddTimeWarpStateDevToolsProject(project, projectResourceName);
    projectResourceResourceBuilder.Resource.Name.ShouldBe(projectResourceName);
  }

  public static void RejectAMissingExplicitProjectPath()
  {
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();
    Should.Throw<InvalidOperationException>
    (
      () => distributedApplicationBuilder.AddTimeWarpStateDevToolsProject(Path.Combine(Path.GetTempPath(), "missing-devtools.csproj"))
    );
  }

  public static async Task LabelTheDashboardLinkAndPublishTheEndpoint()
  {
    string root = RepoPaths.Root();
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder();

    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    EndpointAnnotation endpointAnnotation = HttpEndpoint(resourceBuilder.Resource);
    endpointAnnotation.UriScheme.ShouldBe("http");
    endpointAnnotation.Name.ShouldBe(TimeWarpStateDevToolsHosting.UiEndpointName);

    string serverProject = Path.Combine(root, "samples/04-telemetry/server/sample-04-server/sample-04-server.csproj");
    IResourceBuilder<DotnetProjectResource> serverResourceBuilder = distributedApplicationBuilder
      .AddDotnetProject("sample-04-server", serverProject)
      .WithTimeWarpStateDevTools(resourceBuilder);

    serverResourceBuilder.Resource.Annotations.OfType<WaitAnnotation>()
      .ShouldContain(waitAnnotation => waitAnnotation.Resource == resourceBuilder.Resource);

    (await DashboardLabel(resourceBuilder.Resource)).ShouldBe(TimeWarpStateDevToolsHosting.DashboardLinkText);

    Dictionary<string, object> variables = await ApplyEnvironmentCallbacks(serverResourceBuilder.Resource);
    variables.ContainsKey(TimeWarpStateDevToolsHosting.EndpointEnvironmentVariable).ShouldBeTrue();

    bool clientPublishesAnOrigin = serverResourceBuilder.Resource.Annotations
      .OfType<EndpointAnnotation>()
      .Any(endpointAnnotation =>
        string.Equals(endpointAnnotation.Name, "http", StringComparison.OrdinalIgnoreCase)
        || string.Equals(endpointAnnotation.Name, "https", StringComparison.OrdinalIgnoreCase));
    Dictionary<string, object> devtoolsVariables = await ApplyEnvironmentCallbacks(resourceBuilder.Resource);
    devtoolsVariables
      .ContainsKey(TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable)
      .ShouldBe(clientPublishesAnOrigin);
  }

  public static void ResolveTheDotNetHostInOrder()
  {
    const string hostPath = "/opt/dotnet/dotnet";
    const string muxer = "/usr/share/dotnet/dotnet";
    const string muxerExe = "/usr/share/dotnet/DOTNET.EXE";
    const string appHost = "/apps/TwDevToolsConsumer";
    const string root = "/preview/dotnet";
    string rootHost = Path.Combine(root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand(hostPath, muxer, root).ShouldBe(hostPath);
    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand("  " + hostPath + "  ", appHost, null).ShouldBe(hostPath);
    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand(null, muxer, root).ShouldBe(muxer);
    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand("   ", muxerExe, root).ShouldBe(muxerExe);
    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand(null, appHost, root).ShouldBe(rootHost);
    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand(null, appHost, null)
      .ShouldBe(TimeWarpStateDevToolsHosting.AppLaunchCommand);
    TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand(null, null, "   ")
      .ShouldBe(TimeWarpStateDevToolsHosting.AppLaunchCommand);
  }

  public static async Task LeaveTheInspectedAppUnwiredWhenPublishing()
  {
    IDistributedApplicationBuilder distributedApplicationBuilder = CreateBuilder(publish: true);
    distributedApplicationBuilder.ExecutionContext.IsPublishMode.ShouldBeTrue();

    IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
    string serverProject = Path.Combine
    (
      RepoPaths.Root(),
      "samples/04-telemetry/server/sample-04-server/sample-04-server.csproj"
    );
    IResourceBuilder<DotnetProjectResource> serverResourceBuilder = distributedApplicationBuilder
      .AddDotnetProject("sample-04-server", serverProject)
      .WithTimeWarpStateDevTools(resourceBuilder);

    serverResourceBuilder.Resource.Annotations.OfType<WaitAnnotation>()
      .ShouldNotContain(waitAnnotation => waitAnnotation.Resource == resourceBuilder.Resource);

    Dictionary<string, object> variables = await ApplyEnvironmentCallbacks(serverResourceBuilder.Resource);
    variables.ContainsKey(TimeWarpStateDevToolsHosting.EndpointEnvironmentVariable).ShouldBeFalse();

    Dictionary<string, object> devtoolsVariables = await ApplyEnvironmentCallbacks(resourceBuilder.Resource);
    devtoolsVariables.ContainsKey(TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable).ShouldBeFalse();
    devtoolsVariables.ContainsKey(TimeWarpStateDevToolsHosting.AspNetCoreEnvironmentVariable).ShouldBeFalse();
  }

  public static void ShareTheEndpointVariableNameWithTheExporter()
  {
    TimeWarpStateDevToolsHosting.EndpointEnvironmentVariable
      .ShouldBe(TimeWarpStateDevToolsExport.EndpointEnvironmentVariable);
  }

  public static void ShareTheCorsVariableNameWithTheInspector()
  {
    TimeWarpStateDevToolsHosting.CorsOriginsEnvironmentVariable
      .ShouldBe(DevToolsIngestCors.OriginsEnvironmentVariable);
  }

  private static int FreePort()
  {
    using Socket socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
    return ((IPEndPoint)socket.LocalEndPoint!).Port;
  }

  private static string StampedAppPath()
  {
    string? path = typeof(AddTimeWarpStateDevTools_Should).Assembly
      .GetCustomAttributes<AssemblyMetadataAttribute>()
      .FirstOrDefault(assemblyMetadataAttribute => assemblyMetadataAttribute.Key == TimeWarpStateDevToolsHosting.AppPathMetadataKey)
      ?.Value;
    path.ShouldNotBeNullOrWhiteSpace();
    return path;
  }

  private static IDistributedApplicationBuilder CreateBuilder(bool publish = false)
  {
    string[] args = publish ? ["--operation", "publish"] : [];
    return DistributedApplication.CreateBuilder
    (
      new DistributedApplicationOptions
      {
        Args = args,
        DisableDashboard = true,
        AllowUnsecuredTransport = true,
        AssemblyName = "TimeWarp.State.DevTools.Tests",
        ProjectDirectory = Path.Combine(RepoPaths.Root(), "samples/04-telemetry/apphost")
      }
    );
  }

  private static EndpointAnnotation HttpEndpoint(IResource resource)
  {
    return resource.Annotations
      .OfType<EndpointAnnotation>()
      .Where
      (
        endpointAnnotation => string.Equals
        (
          endpointAnnotation.Name,
          TimeWarpStateDevToolsHosting.UiEndpointName,
          StringComparison.OrdinalIgnoreCase
        )
      )
      .ShouldHaveSingleItem();
  }

  private static async Task<string?> DashboardLabel(IResource resource)
  {
    DistributedApplicationExecutionContext distributedApplicationExecutionContext = new(DistributedApplicationOperation.Run);
    EndpointAnnotation endpointAnnotation = new(ProtocolType.Tcp, "http", "http", "http");
    EndpointReference endpointReference = new((IResourceWithEndpoints)resource, endpointAnnotation);
    string? label = null;
    foreach (ResourceUrlsCallbackAnnotation resourceUrlsCallbackAnnotation in resource.Annotations.OfType<ResourceUrlsCallbackAnnotation>())
    {
      ResourceUrlAnnotation resourceUrlAnnotation = new()
      {
        Endpoint = endpointReference,
        Url = "http://localhost:5288"
      };
      ResourceUrlsCallbackContext resourceUrlsCallbackContext = new(distributedApplicationExecutionContext, resource, [resourceUrlAnnotation], CancellationToken.None)
      {
        Logger = NullLogger.Instance
      };
      await resourceUrlsCallbackAnnotation.Callback(resourceUrlsCallbackContext);
      ResourceUrlAnnotation? labeledResourceUrlAnnotation = resourceUrlsCallbackContext.Urls.FirstOrDefault(resourceUrlAnnotation =>
        resourceUrlAnnotation.DisplayText == TimeWarpStateDevToolsHosting.DashboardLinkText);
      if (labeledResourceUrlAnnotation is not null)
      {
        label = labeledResourceUrlAnnotation.DisplayText;
      }
    }

    return label;
  }

  private static async Task<Dictionary<string, object>> ApplyEnvironmentCallbacks(IResource resource)
  {
    DistributedApplicationExecutionContext distributedApplicationExecutionContext = new(DistributedApplicationOperation.Run);
    Dictionary<string, object> variables = [];
    EnvironmentCallbackContext environmentCallbackContext = new(distributedApplicationExecutionContext, resource, variables, CancellationToken.None)
    {
      Logger = NullLogger.Instance
    };

    foreach (EnvironmentCallbackAnnotation environmentCallbackAnnotation in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
    {
      await environmentCallbackAnnotation.Callback(environmentCallbackContext);
    }

    return variables;
  }

  private static async Task<List<object>> ApplyArgumentCallbacks(IResource resource)
  {
    List<object> args = [];
    CommandLineArgsCallbackContext commandLineArgsCallbackContext = new(args, resource, CancellationToken.None)
    {
      Logger = NullLogger.Instance,
      ExecutionContext = new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run)
    };

    foreach (CommandLineArgsCallbackAnnotation commandLineArgsCallbackAnnotation in resource.Annotations.OfType<CommandLineArgsCallbackAnnotation>())
    {
      await commandLineArgsCallbackAnnotation.Callback(commandLineArgsCallbackContext);
    }

    return args;
  }
}
