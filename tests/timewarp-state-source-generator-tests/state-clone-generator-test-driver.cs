#region Purpose
// Runs TimeWarpStateGenerator against in-memory source that references TimeWarp.State, for the clone stage tests.
#endregion

#region Design
// Trusted platform assemblies plus TimeWarp.State and TimeWarp.Mediator let the generator see State<T>
// and let the test compile the emitted cloners. Diagnostics and generated text are both asserted.
// RunAgainstReferencePack uses the Microsoft.NETCore.App.Ref targeting pack. Implementation assemblies
// put System.Threading types in one module, so they hide a namespace-identity bug.
// Platform references are built once and shared: a MetadataReference is immutable.
// CloneSource reads the clone file by hint name: the one generator also emits dispatch methods and the manifest.
// LoadReferenceClone runs the clone: the generator reads a reference assembly and the loaded image is the
// implementation, so private backing fields exist at run time.

// A metadata-only image without private members is what a project reference compiles against
// (ProduceReferenceAssembly): it carries [ReferenceAssembly] and drops private class fields.
// The generator sees a reference assembly. The loaded clone runs against the implementation image, which has the
// private backing fields the reference assembly stripped.
// Metadata references are immutable and safe to share across compilations; building them re-reads every TPA assembly.
#endregion

namespace TimeWarp.State.SourceGenerator.Tests;

internal static class StateCloneGeneratorTestDriver
{
  public static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) Run(string source, bool allowUnsafe = false)
  {
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));
    IEnumerable<MetadataReference> references = PlatformReferences();

    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: "CloneGeneratorTests",
      syntaxTrees: [syntaxTree],
      references: references,
      options: new CSharpCompilationOptions
      (
        OutputKind.DynamicallyLinkedLibrary,
        nullableContextOptions: NullableContextOptions.Enable,
        allowUnsafe: allowUnsafe
      )
    );

    return Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
  }

  public static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) RunAgainstReferencePack(string source)
  {
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));
    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: "CloneGeneratorRefPackTests",
      syntaxTrees: [syntaxTree],
      references: ReferencePackReferences(),
      options: new CSharpCompilationOptions
      (
        OutputKind.DynamicallyLinkedLibrary,
        nullableContextOptions: NullableContextOptions.Enable
      )
    );

    return Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
  }

  public static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) Run
  (
    string source,
    IIncrementalGenerator incrementalGenerator,
    bool allowUnsafe = false
  )
  {
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));
    CSharpCompilation compilationCSharpCompilation = CompilationFor(source: null, syntaxTree, allowUnsafe);
    return Run(compilationCSharpCompilation, incrementalGenerator);
  }

  private static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) Run
  (
    CSharpCompilation compilationCSharpCompilation,
    IIncrementalGenerator incrementalGenerator
  )
  {
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(incrementalGenerator.AsSourceGenerator());
    generatorDriver = generatorDriver.RunGeneratorsAndUpdateCompilation(compilationCSharpCompilation, out Compilation outputCompilation, out _);
    return (generatorDriver.GetRunResult(), outputCompilation);
  }

  private static CSharpCompilation CompilationFor(string? source, SyntaxTree? syntaxTree, bool allowUnsafe)
  {
    SyntaxTree treeSyntaxTree = syntaxTree ?? CSharpSyntaxTree.ParseText(source!, new CSharpParseOptions(LanguageVersion.Latest));
    IEnumerable<MetadataReference> references = PlatformReferences();

    return CSharpCompilation.Create
    (
      assemblyName: "CloneGeneratorTests",
      syntaxTrees: [treeSyntaxTree],
      references: references,
      options: new CSharpCompilationOptions
      (
        OutputKind.DynamicallyLinkedLibrary,
        nullableContextOptions: NullableContextOptions.Enable,
        allowUnsafe: allowUnsafe
      )
    );
  }

  public static string? CloneSource(GeneratorDriverRunResult generatorDriverRunResult) =>
    generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Where(generatedSourceResult => generatedSourceResult.HintName == CloneEmitter.HintName)
      .Select(generatedSourceResult => generatedSourceResult.SourceText.ToString())
      .SingleOrDefault();

  public static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation) RunWithMetadataBase(
    string baseSource,
    string derivedSource,
    bool referenceAssembly = false,
    string baseAssemblyName = "CloneGeneratorBase",
    string? implementationDirectory = null,
    bool nuGetLayout = false)
  {
    CSharpParseOptions parseOptionsCSharpParseOptions = new(LanguageVersion.Latest);
    IEnumerable<MetadataReference> platform = PlatformReferences();

    CSharpCompilation baseCompilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: baseAssemblyName,
      syntaxTrees: [CSharpSyntaxTree.ParseText(baseSource, parseOptionsCSharpParseOptions)],
      references: platform,
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
    );

    using MemoryStream memoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitOptions emitOptions = new(metadataOnly: referenceAssembly, includePrivateMembers: !referenceAssembly);
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = baseCompilationCSharpCompilation.Emit(memoryStream, options: emitOptions);
    if (!emitResult.Success)
    {
      throw new InvalidOperationException(string.Join(Environment.NewLine, emitResult.Diagnostics));
    }

    memoryStream.Position = 0;
    string? referencePath = null;
    if (implementationDirectory is not null)
    {
      string file = baseAssemblyName + ".dll";
      referencePath = nuGetLayout
        ? Path.Combine(implementationDirectory, "ref", "net11.0", file)
        : Path.Combine(implementationDirectory, "ref", file);
      if (nuGetLayout)
      {
        implementationDirectory = Directory.CreateDirectory(Path.Combine(implementationDirectory, "lib", "net11.0")).FullName;
      }

      using FileStream implementationFileStream = File.Create(Path.Combine(implementationDirectory, file));
      baseCompilationCSharpCompilation.Emit(implementationFileStream).Success.ShouldBeTrue();
    }

    IEnumerable<MetadataReference> references = platform.Append(MetadataReference.CreateFromStream(memoryStream, filePath: referencePath));
    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: "CloneGeneratorTests",
      syntaxTrees: [CSharpSyntaxTree.ParseText(derivedSource, parseOptionsCSharpParseOptions)],
      references: references,
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(new TimeWarpStateGenerator().AsSourceGenerator());
    generatorDriver = generatorDriver.RunGeneratorsAndUpdateCompilation(compilationCSharpCompilation, out Compilation outputCompilation, out _);
    return (generatorDriver.GetRunResult(), outputCompilation);
  }

  public static (GeneratorDriverRunResult RunResult, Compilation OutputCompilation, Assembly Loaded) LoadReferenceClone(
    string baseSource,
    string derivedSource,
    string baseAssemblyName)
  {
    CSharpParseOptions parseOptionsCSharpParseOptions = new(LanguageVersion.Latest);
    IEnumerable<MetadataReference> platform = PlatformReferences();
    CSharpCompilation baseCompilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: baseAssemblyName,
      syntaxTrees: [CSharpSyntaxTree.ParseText(baseSource, parseOptionsCSharpParseOptions)],
      references: platform,
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
    );

    byte[] implementation = EmitImage(baseCompilationCSharpCompilation, metadataOnly: false);
    byte[] reference = EmitImage(baseCompilationCSharpCompilation, metadataOnly: true);
    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: "CloneGeneratorTests",
      syntaxTrees: [CSharpSyntaxTree.ParseText(derivedSource, parseOptionsCSharpParseOptions)],
      references: platform.Append(MetadataReference.CreateFromImage(reference)),
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(new TimeWarpStateGenerator().AsSourceGenerator());
    generatorDriver = generatorDriver.RunGeneratorsAndUpdateCompilation(compilationCSharpCompilation, out Compilation outputCompilation, out _);
    byte[] generated = EmitImage(outputCompilation, metadataOnly: false);
    ReferenceCloneLoadContext referenceCloneLoadContext = new(baseAssemblyName, implementation);
    Assembly loadedAssembly = referenceCloneLoadContext.LoadFromStream(new MemoryStream(generated));
    return (generatorDriver.GetRunResult(), outputCompilation, loadedAssembly);
  }

  private static IEnumerable<MetadataReference> ReferencePackReferences()
  {
    string runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)
      ?? throw new InvalidOperationException("The runtime assembly has no directory.");
    string runtimeVersion = Path.GetFileName(runtimeDirectory);
    string? dotnetRoot = new DirectoryInfo(runtimeDirectory).Parent?.Parent?.Parent?.FullName
      ?? Environment.GetEnvironmentVariable("DOTNET_ROOT");
    if (string.IsNullOrEmpty(dotnetRoot))
    {
      throw new InvalidOperationException("The dotnet root could not be found.");
    }

    string packRoot = Path.Combine(dotnetRoot, "packs", "Microsoft.NETCore.App.Ref");
    string refDirectory = Path.Combine(packRoot, runtimeVersion, "ref", "net11.0");
    if (!Directory.Exists(refDirectory))
    {
      refDirectory = Directory.Exists(packRoot)
        ? Directory.GetDirectories(packRoot)
          .Select(path => Path.Combine(path, "ref", "net11.0"))
          .Where(Directory.Exists)
          .OrderByDescending(path => path, StringComparer.Ordinal)
          .FirstOrDefault() ?? string.Empty
        : string.Empty;
    }

    if (!Directory.Exists(refDirectory))
    {
      throw new InvalidOperationException($"No net11.0 reference pack under {packRoot}.");
    }

    return Directory.GetFiles(refDirectory, "*.dll")
      .Select(path => MetadataReference.CreateFromFile(path))
      .Append(MetadataReference.CreateFromFile(typeof(TimeWarp.State.State<>).Assembly.Location))
      .Append(MetadataReference.CreateFromFile(typeof(TimeWarp.Mediator.IAction).Assembly.Location));
  }

  private static readonly Lazy<MetadataReference[]> CachedPlatformReferencesLazy = new(() =>
    ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
    .Split(Path.PathSeparator)
    .Select(path => MetadataReference.CreateFromFile(path))
    .Append(MetadataReference.CreateFromFile(typeof(TimeWarp.State.State<>).Assembly.Location))
    .Append(MetadataReference.CreateFromFile(typeof(TimeWarp.Mediator.IAction).Assembly.Location))
    .ToArray());

  private static IEnumerable<MetadataReference> PlatformReferences() => CachedPlatformReferencesLazy.Value;

  private static byte[] EmitImage(Compilation compilation, bool metadataOnly)
  {
    using MemoryStream memoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = compilation.Emit(
      memoryStream,
      options: new Microsoft.CodeAnalysis.Emit.EmitOptions(metadataOnly: metadataOnly, includePrivateMembers: !metadataOnly));
    if (!emitResult.Success)
    {
      throw new InvalidOperationException(string.Join(Environment.NewLine, emitResult.Diagnostics));
    }

    return memoryStream.ToArray();
  }

  private sealed class ReferenceCloneLoadContext : AssemblyLoadContext
  {
    private readonly string ImplementationName;
    private readonly byte[] Implementation;

    public ReferenceCloneLoadContext(string implementationName, byte[] implementation)
      : base(name: "clone-" + implementationName, isCollectible: false)
    {
      ImplementationName = implementationName;
      Implementation = implementation;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
      if (assemblyName.Name == ImplementationName)
      {
        return LoadFromStream(new MemoryStream(Implementation));
      }

      return Default.LoadFromAssemblyName(assemblyName);
    }
  }
}
