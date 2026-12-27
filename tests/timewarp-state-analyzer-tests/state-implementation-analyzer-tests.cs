#region Purpose
// Tests for StateImplementationAnalyzer (TWS0009): a concrete TimeWarp.State state needs a public constructor DI can call.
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
  public static async Task Given_Indirect_States_Without_Injectable_Constructors()
  {
    const string TestCode =
      """
      using System;
      using TimeWarp.State;

      public abstract class Cache<T> : State<T> where T : Cache<T>
      {
        public override void Initialize() { }
      }

      public sealed class {|#0:CloneState|} : Cache<CloneState>, ICloneable
      {
        private CloneState() { }
        public object Clone() => MemberwiseClone();
      }

      public sealed class {|#2:InternalState|} : Cache<InternalState>
      {
        internal InternalState() { }
      }

      public sealed class {|#1:ValueState|} : Cache<ValueState>
      {
        public ValueState(Guid id) { }
        public ValueState(DateTime date) { }
        public ValueState(DayOfWeek day) { }
        public ValueState(int count) { }
        public ValueState(IServiceProvider services, string name) { }
        public ValueState(ref IServiceProvider services) { }
      }

      public sealed class DefaultState : Cache<DefaultState> { }

      public sealed class OptionalState : Cache<OptionalState>
      {
        public OptionalState(int count = 0) { }
      }
      """;

    var cSharpAnalyzerTest = AnalyzerTestFactory.Create<StateImplementationAnalyzer>(TestCode);
    cSharpAnalyzerTest.ExpectedDiagnostics.Add(new DiagnosticResult("TWS0009", DiagnosticSeverity.Error).WithLocation(0).WithArguments("CloneState"));
    cSharpAnalyzerTest.ExpectedDiagnostics.Add(new DiagnosticResult("TWS0009", DiagnosticSeverity.Error).WithLocation(1).WithArguments("ValueState"));
    cSharpAnalyzerTest.ExpectedDiagnostics.Add(new DiagnosticResult("TWS0009", DiagnosticSeverity.Error).WithLocation(2).WithArguments("InternalState"));
    await cSharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_TimeWarpState_WithPrivateConstructor()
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

public class Should_Not_Trigger_TWS0009_For_InjectableCtor_Or_Abstract
{
  public static async Task Given_PublicParameterizedCtor()
  {
    const string TestCode =
      """
      using TimeWarp.State;

      public class CountState : State<CountState>
      {
        public CountState(int value) { }
        public CountState(System.IServiceProvider services) { }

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
