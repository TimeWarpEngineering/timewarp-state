#region Purpose
// Proves an AppHost outside this repo starts the inspector from the packed packages alone.
#endregion

#region Design
// Packs TimeWarp.State.DevTools.App and TimeWarp.State.DevTools.Hosting into a temp feed, restores
// a temp AppHost that PackageReferences Hosting only, and reads the stamped assembly metadata.
// The stamped path has to sit in that temp package folder, not in this repo. The consumer
// build sets NUGET_PACKAGES to that folder: the variable beats nuget.config, and the repo
// test runner points it at artifacts/nuget-packages. The test builds the
// same executable resource AddTimeWarpStateDevTools adds, then starts the packaged dll with that
// resource's command, the dll's directory as the working directory, and ASPNETCORE_HTTP_PORTS.
// It requests the inspector page, /_framework/blazor.web.js, and logo.png. The page head links
// that PNG. The response is 200 image/png and matches assets/logo.png. The nupkg lists
// tools/wwwroot/logo.png. The package must not ship appsettings.Development.json, tsconfig.json,
// web.config, or XML doc files.

// Package paths are tools/file, not a tfm folder plus /tools/.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class PackagedDevToolsApp_Should
{
  public static async Task StartFromAnOutOfTreeAppHost()
  {
    string repo = RepoPaths.Root();
    string root = Directory.CreateTempSubdirectory("tw-devtools-consumer-").FullName;
    string feed = Path.Combine(root, "feed");
    string packages = Path.Combine(root, "packages");
    string publish = Path.Combine(root, "publish");
    string consumer = Path.Combine(root, "apphost");
    Directory.CreateDirectory(feed);
    Directory.CreateDirectory(consumer);
    Path.GetFullPath(consumer).StartsWith(repo, StringComparison.Ordinal).ShouldBeFalse();

    try
    {
      string version = PackageVersion(repo);
      string appHostVersion = System.Xml.Linq.XDocument.Load(Path.Combine(repo, "Directory.Packages.props"))
        .Descendants("PackageVersion")
        .Single(xElement => (string?)xElement.Attribute("Include") == "Aspire.Hosting.AppHost")
        .Attribute("Version")?.Value ?? throw new InvalidOperationException("Missing Aspire.Hosting.AppHost version.");
      await RunAsync
      (
        repo,
        "dotnet",
        [
          "pack",
          Path.Combine(repo, "source/timewarp-state-devtools-app/timewarp-state-devtools-app.csproj"),
          "--configuration", "Release",
          "--output", feed,
          "-p:GeneratePackageOnBuild=false",
          $"-p:DevToolsToolsDir={publish}{Path.DirectorySeparatorChar}"
        ]
      );
      await RunAsync
      (
        repo,
        "dotnet",
        [
          "pack",
          Path.Combine(repo, "source/timewarp-state-devtools-hosting/timewarp-state-devtools-hosting.csproj"),
          "--configuration", "Release",
          "--output", feed,
          "--no-dependencies",
          "-p:GeneratePackageOnBuild=false"
        ]
      );

      File.WriteAllText(Path.Combine(consumer, "global.json"), File.ReadAllText(Path.Combine(repo, "global.json")));
      File.WriteAllText
      (
        Path.Combine(consumer, "nuget.config"),
        $"""
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <config>
            <add key="globalPackagesFolder" value="{packages}" />
          </config>
          <packageSources>
            <clear />
            <add key="local" value="{feed}" />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
        </configuration>
        """
      );
      File.WriteAllText
      (
        Path.Combine(consumer, "tw-devtools-consumer.csproj"),
        $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>net11.0</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <IsAspireHost>true</IsAspireHost>
            <AspireUseCliBundle>true</AspireUseCliBundle>
            <AssemblyName>TwDevToolsConsumer</AssemblyName>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Aspire.Hosting.AppHost" Version="{appHostVersion}" />
            <PackageReference Include="TimeWarp.State.DevTools.Hosting" Version="{version}" />
          </ItemGroup>
        </Project>
        """
      );
      File.WriteAllText
      (
        Path.Combine(consumer, "program.cs"),
        """
        using Aspire.Hosting;
        using TimeWarp.State.DevTools.Hosting;

        IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);
        builder.AddTimeWarpStateDevTools();
        builder.Build().Run();
        """
      );

      string appPackage = Directory.GetFiles(feed, "*.nupkg")
        .Single(path => Path.GetFileName(path).Contains("DevTools.App", StringComparison.OrdinalIgnoreCase));
      AssertPackagedTools(appPackage);

      await RunAsync
      (
        consumer,
        "dotnet",
        ["build", "--configuration", "Debug"],
        new Dictionary<string, string> { ["NUGET_PACKAGES"] = packages }
      );

      string consumerAssembly = Path.Combine(consumer, "bin", "Debug", "net11.0", "TwDevToolsConsumer.dll");
      File.Exists(consumerAssembly).ShouldBeTrue();
      string? appPath = ReadAppPath(consumerAssembly);
      appPath.ShouldNotBeNullOrWhiteSpace();
      File.Exists(appPath).ShouldBeTrue();
      Path.GetFileName(appPath).ShouldBe(TimeWarpStateDevToolsHosting.AppAssemblyFileName);
      Path.GetFullPath(appPath).StartsWith(repo, StringComparison.Ordinal).ShouldBeFalse();
      appPath.Contains("timewarp.state.devtools.app", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
      appPath.Contains($"{Path.DirectorySeparatorChar}tools{Path.DirectorySeparatorChar}", StringComparison.Ordinal).ShouldBeTrue();
      appPath.Contains("timewarp-state-devtools.csproj", StringComparison.Ordinal).ShouldBeFalse();
      Path.GetFullPath(appPath).StartsWith(Path.GetFullPath(packages), StringComparison.Ordinal).ShouldBeTrue();

      IDistributedApplicationBuilder distributedApplicationBuilder = DistributedApplication.CreateBuilder
      (
        new DistributedApplicationOptions
        {
          Args = [],
          DisableDashboard = true,
          AllowUnsecuredTransport = true,
          AssemblyName = "TimeWarp.State.DevTools.Tests",
          ProjectDirectory = Path.Combine(repo, "samples/04-telemetry/apphost")
        }
      );
      IResourceBuilder<ExecutableResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpStateDevTools();
      string command = resourceBuilder.Resource.Command;
      command.ShouldBe(TimeWarpStateDevToolsHosting.ResolveAppLaunchCommand());
      resourceBuilder.Resource.WorkingDirectory.ShouldNotBeNullOrWhiteSpace();

      int port = FreePort();
      string? directory = Path.GetDirectoryName(appPath);
      directory.ShouldNotBeNullOrWhiteSpace();
      using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(45));
      Task<CommandOutput> running = Shell.Builder(command)
        .WithArguments(appPath)
        .WithWorkingDirectory(directory)
        .WithEnvironmentVariable(TimeWarpStateDevToolsHosting.HttpPortsEnvironmentVariable, port.ToString())
        .WithNoValidation()
        .CaptureAsync(cancellationTokenSource.Token);
      try
      {
        using HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(2) };
        string? body = null;
        HttpStatusCode? httpStatusCode = null;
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
            using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync($"http://127.0.0.1:{port}/");
            if (!httpResponseMessage.IsSuccessStatusCode)
            {
              await Task.Delay(250);
              continue;
            }

            body = await httpResponseMessage.Content.ReadAsStringAsync();
            using HttpResponseMessage scriptHttpResponseMessage = await httpClient.GetAsync
            (
              $"http://127.0.0.1:{port}/_framework/blazor.web.js"
            );
            httpStatusCode = scriptHttpResponseMessage.StatusCode;
            break;
          }
          catch (HttpRequestException)
          {
            await Task.Delay(250);
          }
        }

        body.ShouldNotBeNullOrWhiteSpace();
        body.ShouldContain("TimeWarp DevTools");
        httpStatusCode.ShouldBe(HttpStatusCode.OK);
        AssertIcon(body, repo);
        using HttpResponseMessage iconHttpResponseMessage = await httpClient.GetAsync($"http://127.0.0.1:{port}/logo.png");
        iconHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
        iconHttpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");
        byte[] served = await iconHttpResponseMessage.Content.ReadAsByteArrayAsync();
        served.ShouldBe(File.ReadAllBytes(Path.Combine(repo, "assets", "logo.png")));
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
    finally
    {
      try
      {
        Directory.Delete(root, recursive: true);
      }
      catch (IOException)
      {
      }
    }
  }

  private static void AssertPackagedTools(string packagePath)
  {
    using FileStream fileStream = File.OpenRead(packagePath);
    using System.IO.Compression.ZipArchive zipArchive = new(fileStream, System.IO.Compression.ZipArchiveMode.Read);
    var names = zipArchive.Entries
      .Select(zipArchiveEntry => zipArchiveEntry.FullName.Replace('\\', '/'))
      .ToList();
    names.ShouldContain(name => name.EndsWith("tools/wwwroot/_framework/blazor.web.js", StringComparison.Ordinal));
    names.ShouldContain(name => name.EndsWith("tools/wwwroot/logo.png", StringComparison.Ordinal));
    names.ShouldNotContain(name => name.EndsWith("tools/wwwroot/logo.svg", StringComparison.OrdinalIgnoreCase));
    names.ShouldNotContain(name => IsToolsPackageEntry(name) && name.EndsWith("appsettings.Development.json", StringComparison.OrdinalIgnoreCase));
    names.ShouldNotContain(name => IsToolsPackageEntry(name) && name.EndsWith("tsconfig.json", StringComparison.OrdinalIgnoreCase));
    names.ShouldNotContain(name => IsToolsPackageEntry(name) && name.EndsWith("web.config", StringComparison.OrdinalIgnoreCase));
    names.ShouldNotContain(name => IsToolsPackageEntry(name) && name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));
    names.ShouldContain(name => IsToolsPackageEntry(name) && name.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase));

    System.IO.Compression.ZipArchiveEntry zipArchiveEntry = zipArchive.Entries.Single
    (
      zipArchiveEntry => zipArchiveEntry.FullName.Replace('\\', '/').EndsWith("tools/wwwroot/logo.png", StringComparison.Ordinal)
    );
    using Stream iconStream = zipArchiveEntry.Open();
    using MemoryStream memoryStream = new();
    iconStream.CopyTo(memoryStream);
    memoryStream.ToArray().ShouldBe(File.ReadAllBytes(Path.Combine(RepoPaths.Root(), "assets", "logo.png")));
  }

  private static void AssertIcon(string body, string repo)
  {
    int headStart = body.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
    int headEnd = body.IndexOf("</head>", headStart < 0 ? 0 : headStart, StringComparison.OrdinalIgnoreCase);
    headStart.ShouldBeGreaterThanOrEqualTo(0);
    headEnd.ShouldBeGreaterThan(headStart);
    string head = body[headStart..headEnd];
    head.ShouldContain("rel=\"icon\"");
    head.ShouldContain("type=\"image/png\"");
    head.ShouldContain("href=\"logo.png\"");
    head.ShouldNotContain("image/svg+xml");
    head.ShouldNotContain("apple-touch-icon");
    File.Exists(Path.Combine(repo, "source", "timewarp-state-devtools", "wwwroot", "logo.png")).ShouldBeFalse();
  }

  private static bool IsToolsPackageEntry(string name)
  {
    return name.StartsWith("tools/", StringComparison.OrdinalIgnoreCase)
      || name.Contains("/tools/", StringComparison.OrdinalIgnoreCase);
  }

  private static string PackageVersion(string repo)
  {
    string props = File.ReadAllText(Path.Combine(repo, "source", "Directory.Build.props"));
    const string open = "<Version>";
    int start = props.IndexOf(open, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0);
    start += open.Length;
    int end = props.IndexOf("</Version>", start, StringComparison.Ordinal);
    end.ShouldBeGreaterThan(start);
    return props[start..end];
  }

  private static async Task RunAsync
  (
    string workingDirectory,
    string fileName,
    IReadOnlyList<string> arguments,
    IReadOnlyDictionary<string, string>? environment = null
  )
  {
    ShellBuilder shellBuilder = Shell.Builder(fileName)
      .WithArguments(arguments.ToArray())
      .WithWorkingDirectory(workingDirectory)
      .WithTimeout(TimeSpan.FromMinutes(20))
      .WithNoValidation();
    if (environment is not null)
    {
      foreach (KeyValuePair<string, string> keyValuePair in environment)
      {
        shellBuilder = shellBuilder.WithEnvironmentVariable(keyValuePair.Key, keyValuePair.Value);
      }
    }

    CommandOutput commandOutput = await shellBuilder.CaptureAsync();

    if (commandOutput.TimedOut)
    {
      throw new TimeoutException
      (
        $"{fileName} {string.Join(' ', arguments)} did not finish.{Environment.NewLine}{commandOutput.Stdout}{Environment.NewLine}{commandOutput.Stderr}"
      );
    }

    if (!commandOutput.Success)
    {
      throw new InvalidOperationException
      (
        $"{fileName} {string.Join(' ', arguments)} exited {commandOutput.ExitCode}.{Environment.NewLine}{commandOutput.Stdout}{Environment.NewLine}{commandOutput.Stderr}"
      );
    }
  }

  private static int FreePort()
  {
    using TcpListener tcpListener = new(IPAddress.Loopback, 0);
    tcpListener.Start();
    return ((IPEndPoint)tcpListener.LocalEndpoint).Port;
  }

  private static string? ReadAppPath(string assemblyPath)
  {
    using FileStream fileStream = File.OpenRead(assemblyPath);
    using PEReader pePEReader = new(fileStream);
    MetadataReader metadataReader = pePEReader.GetMetadataReader();
    AssemblyDefinition assemblyDefinition = metadataReader.GetAssemblyDefinition();
    foreach (CustomAttributeHandle customAttributeHandle in assemblyDefinition.GetCustomAttributes())
    {
      CustomAttribute customAttribute = metadataReader.GetCustomAttribute(customAttributeHandle);
      if (customAttribute.Constructor.Kind != HandleKind.MemberReference)
      {
        continue;
      }

      MemberReference memberReference = metadataReader.GetMemberReference((MemberReferenceHandle)customAttribute.Constructor);
      if (memberReference.Parent.Kind != HandleKind.TypeReference)
      {
        continue;
      }

      TypeReference typeReference = metadataReader.GetTypeReference((TypeReferenceHandle)memberReference.Parent);
      if (!string.Equals(metadataReader.GetString(typeReference.Name), "AssemblyMetadataAttribute", StringComparison.Ordinal))
      {
        continue;
      }

      CustomAttributeValue<string> customAttributeValue = customAttribute.DecodeValue(MetadataTypeProvider.InstanceMetadataTypeProvider);
      if (customAttributeValue.FixedArguments.Length == 2
        && customAttributeValue.FixedArguments[0].Value is string key
        && string.Equals(key, TimeWarpStateDevToolsHosting.AppPathMetadataKey, StringComparison.Ordinal)
        && customAttributeValue.FixedArguments[1].Value is string value)
      {
        return value;
      }
    }

    return null;
  }

  private sealed class MetadataTypeProvider : ICustomAttributeTypeProvider<string>
  {
    internal static readonly MetadataTypeProvider InstanceMetadataTypeProvider = new();

    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();

    public string GetSystemType() => "System.Type";

    public string GetSZArrayType(string elementType) => elementType + "[]";

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => "";

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => "";

    public string GetTypeFromSerializedName(string name) => name;

    public PrimitiveTypeCode GetUnderlyingEnumType(string type) => PrimitiveTypeCode.Int32;

    public bool IsSystemType(string type) => string.Equals(type, "System.Type", StringComparison.Ordinal);
  }
}
