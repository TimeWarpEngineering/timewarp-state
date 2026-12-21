#region Purpose
// State manifest (TimeWarpStateGenerator, ManifestEmitter): the JSON document, when it is emitted, and its three
// readers: StateManifest.Parse, StateManifest.FromAssembly on a loaded assembly, and an analyzer reading the
// assembly attribute from a referenced assembly's metadata.
#endregion

#region Design
// The JSON is pinned exactly for one representative state, so a format change is a deliberate test change. The
// round-trip test emits the generated assembly, loads it into a collectible context that shares TimeWarp.State with
// the test, and reads the manifest the way DevTools export does. The metadata test is what an architecture coverage
// analyzer does: it reads AttributeData from IAssemblySymbol.GetAttributes() on a compiled reference.
// [TrackAction] and LoadPersistentStateRequest (which the generated Load sends) live in TimeWarp.State.Plus, which
// the host does not reference, so the source declares stand-ins with the same metadata names.

// What a consumer analyzer (for example an architecture coverage check) does: read the attribute from metadata.
#endregion

// ReSharper disable InconsistentNaming
namespace StateManifest_;

internal static class ManifestSources
{
  public const string Counter =
    """
    namespace TimeWarp.Features.ActionTracking
    {
      [System.AttributeUsage(System.AttributeTargets.Class)]
      public sealed class TrackActionAttribute : System.Attribute { }
    }

    namespace TimeWarp.State.Plus.PersistentState
    {
      public sealed class LoadPersistentStateRequest(System.Type stateType) : TimeWarp.Mediator.IRequest
      {
        public System.Type StateType { get; } = stateType;
      }
    }

    namespace App.Counter
    {
      using TimeWarp.Features.ActionTracking;
      using TimeWarp.Features.Persistence;
      using TimeWarp.Mediator;
      using TimeWarp.State;

      [PersistentState(PersistentStateMethod.LocalStorage)]
      public sealed partial class CounterState : State<CounterState>
      {
        public int Count { get; private set; }

        public override void Initialize() { }

        public static class AddActionSet
        {
          [CatalogAction(Description = "Add to the count.")]
          [TrackAction]
          public sealed record Action(int Amount, string Note = "x") : IAction;
        }

        public static class ResetActionSet
        {
          public sealed class Action : IAction { }
        }
      }

      public sealed class EmptyState : State<EmptyState>, System.ICloneable
      {
        public override void Initialize() { }
        public object Clone() => new EmptyState();
      }

      public abstract class BaseState<T> : State<T> where T : BaseState<T> { }
    }
    """;

  public const string ExpectedJson =
    """{"version":1,"assembly":"Manifest.Tests","states":[""" +
    """{"type":"App.Counter.CounterState","name":"CounterState","persistent":"LocalStorage","clone":"generated","actions":[""" +
    """{"type":"App.Counter.CounterState+AddActionSet+Action","name":"AddActionSet.Action","method":"Add","parameters":[""" +
    """{"name":"Amount","type":"int","default":null,"required":true},{"name":"Note","type":"string","default":"\"x\"","required":false}],""" +
    "\"catalog\":\"Counter.Add\",\"tracked\":true,\"origin\":\"source\",\"handler\":null,\"response\":null}," +
    """{"type":"App.Counter.CounterState+ResetActionSet+Action","name":"ResetActionSet.Action","method":"Reset","parameters":[],"catalog":null,"tracked":false,"origin":"source","handler":null,"response":null}]},""" +
    """{"type":"App.Counter.EmptyState","name":"EmptyState","persistent":null,"clone":"cloneable","actions":[]}]}""";

  public static (GeneratorDriver Driver, Compilation Output) Run(string source, string assemblyName = "Manifest.Tests")
  {
    (GeneratorDriver generatorDriver, Compilation compilation, _) =
      GeneratorTestHost.Run(GeneratorTestHost.CreateCompilation(source, assemblyName), new TimeWarpStateGenerator());
    return (generatorDriver, compilation);
  }

  public static string? ManifestSource(GeneratorDriver generatorDriver) =>
    generatorDriver.GetRunResult().Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .Where(generatedSourceResult => generatedSourceResult.HintName == ManifestEmitter.HintName)
      .Select(generatedSourceResult => generatedSourceResult.SourceText.ToString())
      .SingleOrDefault();

  public static byte[] Emit(Compilation compilation)
  {
    using MemoryStream memoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = compilation.Emit(memoryStream);
    emitResult.Success.ShouldBeTrue(string.Join(Environment.NewLine, emitResult.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)));
    return memoryStream.ToArray();
  }
}

public class Should_Emit_Manifest
{
  public static void Given_States_And_Actions()
  {
    (GeneratorDriver generatorDriver, Compilation compilation) = ManifestSources.Run(ManifestSources.Counter);

    string source = ManifestSources.ManifestSource(generatorDriver).ShouldNotBeNull();
    source.ShouldContain("[assembly: global::TimeWarp.State.StateManifestAttribute(global::Manifest.Tests.TimeWarpStateManifest.Version, global::Manifest.Tests.TimeWarpStateManifest.Json)]");
    source.ShouldContain("internal static class TimeWarpStateManifest");
    source.ShouldContain("public const int Version = 1;");
    GeneratorTestHost.ShouldCompile(compilation);
  }

  public static void Given_States_The_Json_Is_Exact()
  {
    (GeneratorDriver generatorDriver, Compilation compilation) = ManifestSources.Run(ManifestSources.Counter);
    GeneratorTestHost.ShouldCompile(compilation);

    INamedTypeSymbol namedTypeSymbol = compilation.GetTypeByMetadataName("Manifest.Tests.TimeWarpStateManifest").ShouldNotBeNull();
    IFieldSymbol fieldSymbol = namedTypeSymbol.GetMembers("Json").OfType<IFieldSymbol>().Single();
    fieldSymbol.ConstantValue.ShouldBe(ManifestSources.ExpectedJson);
    ManifestSources.ManifestSource(generatorDriver).ShouldNotBeNull();
  }

  public static void Given_No_State_Emits_Nothing()
  {
    const string Source =
      """
      namespace App;

      public sealed class Plain { }
      """;

    (GeneratorDriver generatorDriver, _) = ManifestSources.Run(Source);
    ManifestSources.ManifestSource(generatorDriver).ShouldBeNull();
  }

  public static void Given_No_TimeWarp_State_Reference_Emits_Nothing()
  {
    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: "Manifest.Bare",
      syntaxTrees: [GeneratorTestHost.Parse("namespace App { public interface IState { } public sealed class S : IState { } }", "Host.cs")],
      references: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
    );

    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
    ManifestSources.ManifestSource(generatorDriver).ShouldBeNull();
  }
}

public class Should_Read_Manifest
{
  public static void Given_Parse()
  {
    StateManifest stateManifest = StateManifest.Parse(ManifestSources.ExpectedJson);

    stateManifest.Version.ShouldBe(StateManifest.CurrentVersion);
    stateManifest.AssemblyName.ShouldBe("Manifest.Tests");
    stateManifest.States.Select(stateManifestState => stateManifestState.Name).ShouldBe(["CounterState", "EmptyState"]);

    StateManifestState stateManifestState = stateManifest.States[0];
    stateManifestState.Type.ShouldBe("App.Counter.CounterState");
    stateManifestState.Persistent.ShouldBe("LocalStorage");
    stateManifestState.CloneKind.ShouldBe("generated");
    stateManifestState.Actions.Count.ShouldBe(2);

    StateManifestAction stateManifestAction = stateManifestState.Actions[0];
    stateManifestAction.Name.ShouldBe("AddActionSet.Action");
    stateManifestAction.Method.ShouldBe("Add");
    stateManifestAction.CatalogName.ShouldBe("Counter.Add");
    stateManifestAction.Tracked.ShouldBeTrue();
    stateManifestAction.Parameters.ShouldBe([new StateManifestParameter("Amount", "int", null, true), new StateManifestParameter("Note", "string", "\"x\"", false)]);

    stateManifest.States[1].CloneKind.ShouldBe("cloneable");
    stateManifest.States[1].Actions.ShouldBeEmpty();
  }

  public static void Given_Newer_Version_With_Unknown_Fields()
  {
    StateManifest stateManifest = StateManifest.Parse
    (
      """{"version":2,"assembly":"A","extra":1,"states":[{"type":"A.S","name":"S","future":{},"actions":[{"type":"A.S+XActionSet+Action","name":"XActionSet.Action"}]}]}"""
    );

    stateManifest.Version.ShouldBe(2);
    StateManifestAction stateManifestAction = stateManifest.States.ShouldHaveSingleItem().Actions.ShouldHaveSingleItem();
    stateManifestAction.Method.ShouldBeNull();
    stateManifestAction.Parameters.ShouldBeEmpty();
    stateManifestAction.Tracked.ShouldBeFalse();
  }

  public static void Given_Not_A_Manifest_Throws()
  {
    Should.Throw<FormatException>(() => StateManifest.Parse("[]"));
    Should.Throw<FormatException>(() => StateManifest.Parse("""{"states":[]}"""));
  }

  public static void Given_Non_Object_Array_Items_Skips_Them()
  {
    StateManifest stateManifest = StateManifest.Parse
    (
      """{"version":1,"assembly":"App","states":[1,"x",null,[],{"type":"App.S","name":"S","clone":"generated","actions":[true,{"type":"App.S+A","name":"A","parameters":[2,{"name":"p","type":"int","required":true}]}]}]}"""
    );

    stateManifest.States.Count.ShouldBe(1);
    stateManifest.States[0].Name.ShouldBe("S");
    stateManifest.States[0].Actions.Count.ShouldBe(1);
    stateManifest.States[0].Actions[0].Parameters.Count.ShouldBe(1);
    stateManifest.States[0].Actions[0].Parameters[0].Required.ShouldBeTrue();
  }

  public static void Given_Non_Array_Collections_Reads_Them_As_Empty()
  {
    StateManifest stateManifest = StateManifest.Parse("""{"version":1,"states":{"type":"App.S"}}""");
    stateManifest.States.ShouldBeEmpty();
    stateManifest.AssemblyName.ShouldBe("");
  }

  public static void Given_Loaded_Assembly()
  {
    (_, Compilation compilation) = ManifestSources.Run(ManifestSources.Counter);
    byte[] image = ManifestSources.Emit(compilation);

    AssemblyLoadContext assemblyLoadContext = new("manifest-round-trip", isCollectible: true);
    try
    {
      Assembly loadedAssembly = assemblyLoadContext.LoadFromStream(new MemoryStream(image));
      StateManifest stateManifest = StateManifest.FromAssembly(loadedAssembly).ShouldNotBeNull();
      stateManifest.Json.ShouldBe(ManifestSources.ExpectedJson);
      stateManifest.States.Select(stateManifestState => stateManifestState.Type).ShouldBe(["App.Counter.CounterState", "App.Counter.EmptyState"]);
      loadedAssembly.GetType(stateManifest.States[0].Type).ShouldNotBeNull();
      loadedAssembly.GetType(stateManifest.States[0].Actions[0].Type).ShouldNotBeNull();
    }
    finally
    {
      assemblyLoadContext.Unload();
    }
  }

  public static void Given_Assembly_Without_States() =>
    StateManifest.FromAssembly(typeof(Should_Read_Manifest).Assembly).ShouldBeNull();

  public static void Given_Referenced_Assembly_Metadata()
  {
    (_, Compilation compilation) = ManifestSources.Run(ManifestSources.Counter);
    MetadataReference metadataReference = MetadataReference.CreateFromImage(ManifestSources.Emit(compilation));

    CSharpCompilation consumerCSharpCompilation = GeneratorTestHost.CreateCompilation("namespace Consumer; public static class C { }", "Consumer")
      .AddReferences(metadataReference);
    IAssemblySymbol assemblySymbol = (IAssemblySymbol)consumerCSharpCompilation.GetAssemblyOrModuleSymbol(metadataReference).ShouldNotBeNull();

    AttributeData attributeData = assemblySymbol.GetAttributes()
      .Single(attributeData => attributeData.AttributeClass?.ToDisplayString() == ManifestEmitter.AttributeMetadataName);
    attributeData.ConstructorArguments[0].Value.ShouldBe(StateManifest.CurrentVersion);
    string json = (string)attributeData.ConstructorArguments[1].Value!;
    StateManifest.Parse(json).States.Select(stateManifestState => stateManifestState.Name).ShouldBe(["CounterState", "EmptyState"]);
  }
}
