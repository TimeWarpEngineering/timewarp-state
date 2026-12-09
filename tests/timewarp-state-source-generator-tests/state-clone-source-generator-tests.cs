#region Purpose
// Clone stage (TimeWarpStateGenerator, CloneEmitter): TWSG002 on an unsupported member, ICloneable skips the field clone but is rooted for trimming, and a simple state is registered.
#endregion

#region Design
// The driver compiles inline source against TimeWarp.State. Assertions look at diagnostics and the emitted text,
// then compile the output so a broken cloner fails here.
#endregion

namespace StateCloneSourceGenerator_;

public class Should_Report_TWSG002
{
  public static void Given_Object_Field()
  {
    const string Source =
      """
      using TimeWarp.State;

      public sealed class BoxState : State<BoxState>
      {
        public object Payload { get; set; } = new();
        public override void Initialize() { }
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = StateCloneGeneratorTestDriver.Run(Source);
    IEnumerable<Diagnostic> diagnostics = generatorDriverRunResult.Diagnostics.Concat(outputCompilation.GetDiagnostics());
    diagnostics.Any(diagnostic => diagnostic.Id == StateGeneratorDiagnostics.CloneUnsupportedId).ShouldBeTrue();
  }
}

public class Should_Skip_ICloneable
{
  public static void Given_HandWritten_Clone()
  {
    const string Source =
      """
      using System;
      using TimeWarp.State;

      public sealed class HandState : State<HandState>, ICloneable
      {
        public override void Initialize() { }
        public object Clone() => new HandState();
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = StateCloneGeneratorTestDriver.Run(Source);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    string source = StateCloneGeneratorTestDriver.CloneSource(generatorDriverRunResult).ShouldNotBeNull();
    source.ShouldNotContain("UnsafeAccessor");
    source.ShouldContain("RootStateForTrim<global::HandState>()");
    source.ShouldContain("StateRegistrationRegistry.Register");
    source.ShouldContain("TryAddTransient<global::HandState>");
    outputCompilation.GetDiagnostics()
      .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(diagnostic => diagnostic.ToString())
      .ShouldBeEmpty();
  }
}

public class Should_Emit_Registry_And_UnsafeAccessor
{
  public static void Given_Simple_State()
  {
    const string Source =
      """
      using TimeWarp.State;

      public sealed class CountState : State<CountState>
      {
        public int Count { get; set; }
        public override void Initialize() { }
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = StateCloneGeneratorTestDriver.Run(Source);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    string source = StateCloneGeneratorTestDriver.CloneSource(generatorDriverRunResult).ShouldNotBeNull();
    source.ShouldContain("UnsafeAccessor");
    source.ShouldContain("StateCloneRegistry.Register<global::CountState>");
    source.ShouldContain("StateRegistrationRegistry.Register");
    source.ShouldContain("TryAddTransient<global::CountState>");
    outputCompilation.GetDiagnostics()
      .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(diagnostic => diagnostic.ToString())
      .ShouldBeEmpty();
  }
}

public class Should_Copy_AutoProperties_From_Metadata_Base
{
  public static void Given_Public_AutoProperty_On_Referenced_Base()
  {
    const string BaseSource =
      """
      using TimeWarp.State;

      namespace Foreign;

      public abstract class Holder<TState> : State<TState>
        where TState : Holder<TState>
      {
        public string? Label { get; set; }
      }
      """;

    const string DerivedSource =
      """
      using Foreign;

      public sealed class BoxState : Holder<BoxState>
      {
        public override void Initialize() { }
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) =
      StateCloneGeneratorTestDriver.RunWithMetadataBase(BaseSource, DerivedSource);
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    string source = StateCloneGeneratorTestDriver.CloneSource(generatorDriverRunResult).ShouldNotBeNull();
    source.ShouldContain("\"<Label>k__BackingField\"");
    outputCompilation.GetDiagnostics()
      .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
      .Select(diagnostic => diagnostic.ToString())
      .ShouldBeEmpty();
  }
}
