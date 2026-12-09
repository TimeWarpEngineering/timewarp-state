#region Purpose
// Tests for StateImplementationAnalyzer (TWS0009): a concrete TimeWarp.State state needs ICloneable or an accessible constructor.
#endregion

#region Design
// Includes a foreign State<T> from another namespace to prove the rule only applies to TimeWarp.State. Each test
// builds its own CSharpAnalyzerTest with the pinned Net110 references.
#endregion

// ReSharper disable InconsistentNaming
namespace StateImplementationAnalyzer_;

public class Should_Not_Trigger_TWS0009
{
  public static async Task Given_ForeignState_WithNoCloneOrCtor()
  {
    const string TestCode =
      """
      namespace OtherLib
      {
        public abstract class State<T> { }
      }

      public sealed class ForeignState : OtherLib.State<ForeignState>
      {
        public ForeignState(int value) { }
      }
      """;

    CSharpAnalyzerTest<StateImplementationAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest = new()
    {
      TestCode = TestCode,
      ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies
    };

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }
}

public class Should_Trigger_TWS0009
{
  public static async Task Given_TimeWarpState_WithoutCloneOrAccessibleCtor()
  {
    const string TestCode =
      """
      using TimeWarp.State;

      public class BadState : State<BadState>
      {
        private BadState() { }

        public override void Initialize() { }
      }
      """;

    DiagnosticResult diagnosticResult = new DiagnosticResult("TWS0009", DiagnosticSeverity.Error)
      .WithSpan(3, 14, 3, 22)
      .WithArguments("BadState");

    CSharpAnalyzerTest<StateImplementationAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest = new()
    {
      TestCode = TestCode,
      ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies
    };

    analyzerTestCSharpAnalyzerTest.ExpectedDiagnostics.Add(diagnosticResult);

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }
}

public class Should_Not_Trigger_TWS0009_For_AccessibleCtor_Or_Abstract
{
  public static async Task Given_PublicParameterizedCtor()
  {
    const string TestCode =
      """
      using TimeWarp.State;

      public class CountState : State<CountState>
      {
        public CountState(int value) { }

        public override void Initialize() { }
      }
      """;

    CSharpAnalyzerTest<StateImplementationAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest = new()
    {
      TestCode = TestCode,
      ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies
    };

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_AbstractState()
  {
    const string TestCode =
      """
      using TimeWarp.State;

      public abstract class CacheState<TState> : State<TState>
        where TState : CacheState<TState>
      {
      }
      """;

    CSharpAnalyzerTest<StateImplementationAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest = new()
    {
      TestCode = TestCode,
      ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies
    };

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }
}
