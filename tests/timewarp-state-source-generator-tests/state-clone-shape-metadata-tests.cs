#region Purpose
// Metadata and reference-assembly handling: a type from another assembly is accepted or rejected by field visibility.
#endregion

#region Design
// Each case compiles a base assembly, emits it as an implementation or reference assembly image, and runs the generator
// against a second compilation that references it. Private fields are invisible in a reference assembly, so a type with
// only a computed property is rejected there with a ProduceReferenceAssembly hint (except for framework assemblies).
#endregion

namespace StateCloneSourceGenerator_;

public class Should_Check_Metadata_Types
{
  public static void Trust_Only_Assemblies_With_Audited_State_Bases() =>
    StateClonePlanner.TimeWarpStateAssemblies.SetEquals(["TimeWarp.State", "timewarp-state-plus"]).ShouldBeTrue();

  private static (GeneratorDriverRunResult, Compilation) RunWithImplementation(
    string source, string holder, bool referenceAssembly, bool nuGetLayout = false)
  {
    DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory();
    try
    {
      return StateCloneGeneratorTestDriver.RunWithMetadataBase(source, holder, referenceAssembly,
        implementationDirectory: referenceAssembly ? directoryInfo.FullName : null, nuGetLayout: nuGetLayout);
    }
    finally
    {
      directoryInfo.Delete(recursive: true);
    }
  }

  [Input(false)]
  [Input(true)]
  public static void Given_Reference_With_Only_Visible_Auto_Property_Check_Implementation(bool nuGetLayout)
  {
    const string Source = """
      namespace Foreign;
      public sealed class Dto
      {
        private readonly int Hidden;
        public Dto() => Hidden = 1;
        public int Count { get; set; }
      }
      """;
    const string Holder = """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Dto? Dto { get; set; } }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, _) = RunWithImplementation(Source, Holder, true, nuGetLayout);
    generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem().GetMessage().ShouldContain("private field 'Hidden'");

    (GeneratorDriverRunResult missingGeneratorDriverRunResult, _) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(Source, Holder, referenceAssembly: true);
    missingGeneratorDriverRunResult.Diagnostics.ShouldHaveSingleItem().GetMessage().ShouldContain("implementation assembly could not be inspected");
  }

  public static void Given_Implementation_Base_With_Private_Field()
  {
    const string BaseSource =
      """
      namespace Foreign;
      public class Counter
      {
        private int Hidden;
        public void Bump() => Hidden++;
        public int Visible { get; set; }
      }
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Counter Counter { get; set; } = new(); }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation _) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource);
    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.GetMessage().ShouldContain("private field 'Hidden'");
    diagnostic.Location.IsInSource.ShouldBeTrue();
  }

  public static void Given_Implementation_Type_With_Only_AutoProperties()
  {
    const string BaseSource =
      """
      namespace Foreign;
      public sealed class Dto
      {
        public string? Name { get; set; }
        public int Count { get; init; }
        public int Doubled => Count * 2;
      }
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Dto Dto { get; set; } = new(); }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    outputCompilation.GetDiagnostics()
      .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(diagnostic => diagnostic.ToString())
      .ShouldBeEmpty();
  }

  public static void Given_Reference_Assembly_Record()
  {
    const string BaseSource =
      """
      namespace Foreign;
      public sealed record Dto(string Name, int Count)
      {
        private int Hidden = 1;
      }
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Dto? Dto { get; set; } }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation _) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource, referenceAssembly: true);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    StateCloneGeneratorTestDriver.CloneSource(generatorDriverRunResult).ShouldNotBeNull()
      .ShouldContain("<Name>k__BackingField");
  }

  public static void Given_Reference_Assembly_Type_With_Computed_Property()
  {
    const string BaseSource =
      """
      namespace Foreign;
      public sealed class Dto
      {
        private readonly System.Collections.Generic.List<int> Items = new();
        public int Count => Items.Count;
      }
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Dto? Dto { get; set; } }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation _) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource, referenceAssembly: true);
    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.GetMessage().ShouldContain("reference assembly");
    diagnostic.GetMessage().ShouldContain("ProduceReferenceAssembly=false");
  }

  public static void Given_Framework_Reference_Assembly_Omits_ProduceReferenceAssembly_Hint()
  {
    const string BaseSource =
      """
      namespace Foreign;
      public sealed class Dto
      {
        private readonly System.Collections.Generic.List<int> Items = new();
        public int Count => Items.Count;
      }
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Dto? Dto { get; set; } }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation _) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource, referenceAssembly: true, baseAssemblyName: "System.Foreign");
    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.GetMessage().ShouldContain("reference assembly 'System.Foreign'");
    diagnostic.GetMessage().ShouldNotContain("ProduceReferenceAssembly");
  }

  private const string HierarchySource =
    """
    namespace Foreign;
    public abstract class Shape { public string Name { get; set; } = ""; }
    public class Circle : Shape { public double Radius { get; set; } }
    public class Animal { public string Name { get; set; } = ""; }
    public class Dog : Animal { public System.Collections.Generic.List<string> Tricks { get; set; } = new(); }
    """;

  private const string HierarchyHolder =
    """
    using TimeWarp.State;
    [GenerateClone] public class Holder { public Foreign.Shape? S { get; set; } public Foreign.Animal? A { get; set; } }
    """;

  [Input(false)]
  [Input(true)]
  public static void Given_Metadata_Hierarchy_Dispatches_To_Its_Subtypes(bool referenceAssembly)
  {
    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) =
      RunWithImplementation(HierarchySource, HierarchyHolder, referenceAssembly);
    generatorDriverRunResult.Diagnostics.Select(diagnostic => diagnostic.ToString()).ShouldBeEmpty();
    string source = StateCloneGeneratorTestDriver.CloneSource(generatorDriverRunResult).ShouldNotBeNull();
    source.ShouldContain("case global::Foreign.Circle ");
    source.ShouldContain("case global::Foreign.Dog ");
    outputCompilation.GetDiagnostics()
      .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(diagnostic => diagnostic.ToString())
      .ShouldBeEmpty();
  }

  public static void Given_Metadata_Base_With_Internal_Subtype()
  {
    const string BaseSource =
      """
      namespace Foreign;
      public class Animal { public string Name { get; set; } = ""; }
      internal sealed class Cat : Animal { }
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;
      [GenerateClone] public class Holder { public Foreign.Animal? A { get; set; } }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation _) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource);
    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.Location.IsInSource.ShouldBeTrue();
    diagnostic.GetMessage().ShouldContain("subtype 'Foreign.Cat'");
  }
}
