#region Purpose
// Tests for TimeWarpStateActionAnalyzer (TWS0001): actions must be nested in an ActionSet; records, classes, structs
// and subclasses at top level all report.
#endregion

#region Design
// Each test compiles inline source with the pinned Net110 references (the inline comments still say net10).

// Assuming the error is at the record declaration
// Use net10 reference assemblies so the in-memory compilation's System.Runtime matches the
// net10 TimeWarp.State (and TimeWarp.Mediator) assemblies referenced below (otherwise CS1705).
#endregion

// ReSharper disable InconsistentNaming
namespace TimeWarpStateActionAnalyzer_;

public class Should_Trigger_TWS0001
{
  public static async Task Given_Action_Through_Another_Interface()
  {
    const string TestCode =
      """
      using TimeWarp.Mediator;

      public interface IBaseAction : IAction { }
      public abstract class BaseAction : IBaseAction { }
      public partial class {|#0:Misplaced|} : IBaseAction { }
      public partial class Misplaced { }
      """;

    var analyzerTestCSharpAnalyzerTest = AnalyzerTestFactory.Create<TimeWarpStateActionAnalyzer>(TestCode);
    analyzerTestCSharpAnalyzerTest.ExpectedDiagnostics.Add(
      new DiagnosticResult("TWS0001", DiagnosticSeverity.Error).WithLocation(0).WithArguments("Misplaced"));
    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_InvalidRecord()
  {
    const string TestCode =
      """
      using TimeWarp.State;
      using TimeWarp.Mediator;

      public record SampleInvalidRecordAction : IAction { }
      """;

    DiagnosticResult diagnosticResult = new DiagnosticResult("TWS0001", DiagnosticSeverity.Error)
      .WithSpan(4, 15, 4, 40)
      .WithArguments("SampleInvalidRecordAction");

    var analyzerTestCSharpAnalyzerTest = new CSharpAnalyzerTest<TimeWarpStateActionAnalyzer, FixieVerifier>
    {
      TestCode = TestCode
    };

    analyzerTestCSharpAnalyzerTest.ExpectedDiagnostics.Add(diagnosticResult);
    analyzerTestCSharpAnalyzerTest.ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies;

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_InvalidClass()
  {
    const string TestCode =
      """
      using TimeWarp.State;
      using TimeWarp.Mediator;

      public class SampleInvalidClassAction : IAction { }
      """;

    DiagnosticResult diagnosticResult =
      new DiagnosticResult("TWS0001", DiagnosticSeverity.Error).WithSpan(4, 14, 4, 38)
        .WithArguments("SampleInvalidClassAction");

    var analyzerTestCSharpAnalyzerTest = new CSharpAnalyzerTest<TimeWarpStateActionAnalyzer, FixieVerifier>
    {
      TestCode = TestCode
    };

    analyzerTestCSharpAnalyzerTest.ExpectedDiagnostics.Add(diagnosticResult);
    analyzerTestCSharpAnalyzerTest.ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies;

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_InvalidStruct()
  {
    const string TestCode =
      """
      using TimeWarp.State;
      using TimeWarp.Mediator;

      public struct SampleInvalidStructAction : IAction { }
      """;

    DiagnosticResult diagnosticResult =
      new DiagnosticResult("TWS0001", DiagnosticSeverity.Error).WithSpan(4, 15, 4, 40)
        .WithArguments("SampleInvalidStructAction");

    var analyzerTestCSharpAnalyzerTest = new CSharpAnalyzerTest<TimeWarpStateActionAnalyzer, FixieVerifier>
    {
      TestCode = TestCode
    };

    analyzerTestCSharpAnalyzerTest.ExpectedDiagnostics.Add(diagnosticResult);
    analyzerTestCSharpAnalyzerTest.ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies;

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_InvalidDescendantClass()
  {
    const string TestCode =
      """
      using TimeWarp.State;
      using TimeWarp.Mediator;

      public abstract class AbstractAction: IAction { }
      public class SampleInvalidDescendantClassAction : AbstractAction { }
      """;

    DiagnosticResult diagnosticResult =
      new DiagnosticResult("TWS0001", DiagnosticSeverity.Error).WithSpan(5, 14, 5, 48)
        .WithArguments("SampleInvalidDescendantClassAction");

    var analyzerTestCSharpAnalyzerTest = new CSharpAnalyzerTest<TimeWarpStateActionAnalyzer, FixieVerifier>
    {
      TestCode = TestCode
    };

    analyzerTestCSharpAnalyzerTest.ExpectedDiagnostics.Add(diagnosticResult);
    analyzerTestCSharpAnalyzerTest.ReferenceAssemblies = AnalyzerTestFactory.Net110ReferenceAssemblies;

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));

    await analyzerTestCSharpAnalyzerTest.RunAsync();
  }
}
