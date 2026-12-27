#region Purpose
// TWSG004 explains why a requested catalog entry cannot be emitted.
#endregion

#region Design
// Check the attribute span and the specific failure in the generator driver result.
// The generated sources must still compile when the catalog cannot call a hand-written method.
#endregion

namespace ActionCatalogSourceGenerator_;

public class Should_Report_Catalog_Failure
{
  public static void Given_Action_Outside_A_State()
  {
    const string Source =
      """
      using TimeWarp.State;

      public class Timer
      {
        public static class WaitActionSet
        {
          [CatalogAction(Description = "Waits five seconds.")]
          public sealed record Action;
        }
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, _) = ActionCatalogGeneratorTestDriver.Run(Source);
    AssertCatalogFailure(generatorDriverRunResult, "does not implement IState");
  }

  public static void Given_Record_Action_Without_A_Generatable_Method()
  {
    const string Source =
      """
      using TimeWarp.Mediator;
      using TimeWarp.State;

      public sealed class TimerState : State<TimerState>
      {
        public override void Initialize() { }

        public static class WaitActionSet
        {
          [CatalogAction(Description = "Waits five seconds.")]
          public sealed record Action : IAction;
        }
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, _) = ActionCatalogGeneratorTestDriver.Run(Source);
    generatorDriverRunResult.Diagnostics.Select(diagnostic => diagnostic.Id).Order().ShouldBe(["TWSG003", "TWSG004"]);
    AssertCatalogFailure(generatorDriverRunResult, "is not partial");
  }

  private static void AssertCatalogFailure(GeneratorDriverRunResult generatorDriverRunResult, string reason)
  {
    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.Single(candidateDiagnostic => candidateDiagnostic.Id == "TWSG004");
    diagnostic.Id.ShouldBe("TWSG004");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage().ShouldContain(reason);
    diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan)
      .ShouldBe("CatalogAction(Description = \"Waits five seconds.\")");
  }

  public static void Given_Record_Action_With_A_Method_Of_Another_Signature_Skips_The_Entry()
  {
    const string Source =
      """
      namespace App;

      using TimeWarp.Mediator;
      using TimeWarp.State;

      public sealed partial class TimerState : State<TimerState>
      {
        public override void Initialize() { }

        public static class WaitActionSet
        {
          [CatalogAction(Description = "Waits five seconds.")]
          public sealed record Action : IAction;
        }

        public System.Threading.Tasks.Task Wait(System.Threading.CancellationToken cancellationToken = default) =>
          Sender.Send(new WaitActionSet.Action(), cancellationToken).AsTask();
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation) = ActionCatalogGeneratorTestDriver.Run(Source);

    AssertCatalogFailure(generatorDriverRunResult, "TimerState.Wait");
    generatorDriverRunResult.Results
      .SelectMany(generatorRunResult => generatorRunResult.GeneratedSources)
      .ShouldNotContain(generatedSourceResult => generatedSourceResult.HintName == CatalogEmitter.HintName);
    ActionCatalogGeneratorTestDriver.ShouldCompile(outputCompilation);
  }
}
