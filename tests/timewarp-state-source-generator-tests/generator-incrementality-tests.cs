#region Purpose
// Incrementality tests, Mediator style, for TimeWarpStateGenerator: an unrelated edit leaves every fact step, the
// State graph and every emit step Cached or Unchanged, and adds no source again. A relevant edit is Modified and
// re-emits only what changed.
#endregion

#region Design
// Cached means the step did not run. Unchanged means it ran and produced an equal value, so everything after it is
// Cached. On Roslyn 5.12.0 a CreateSyntaxProvider transform reruns even for unchanged trees. An equal fact
// produces Unchanged and keeps downstream steps cached.
// The clone plan and the assembly fact read CompilationProvider, so they rerun on every edit. The tests pin that they
// come out Unchanged, which keeps State.Graph Cached.
// Output steps (RegisterSourceOutput) must be Cached after an unrelated edit, and the generated text must be identical.
// Per-item emission is pinned too. Adding a state property changes the clone plan, so the graph is Modified, but the
// dispatch methods it projects are Unchanged, so their outputs are Cached and only the clone file is re-added.
// The "edit in the same file" case adds a method far above the action. Methods are not cloned, so the clone plan
// stays equal. A fact that held a span would be Modified, and these facts hold none on the success path.
// Accepting Cached or Unchanged for steps fed by a transform keeps a Roslyn upgrade that reports the other reason
// from failing a test that still proves the output was not re-added.
// Measured on Microsoft.CodeAnalysis.CSharp 4.14.0 (task 142, 2026-11-06), unrelated file added: see Results in the
// task 142 kitchen. Still green on 5.9.0 (task 151) and 5.12.0 (task 157).
#endregion

// ReSharper disable InconsistentNaming
namespace GeneratorIncrementality_;

internal static class IncrementalSources
{
  public const string Unrelated =
    """
    namespace App.Other;

    public static class Helper
    {
      public static int Twice(int value) => value * 2;
    }
    """;

  public const string ActionState =
    """
    namespace App;

    using TimeWarp.Mediator;
    using TimeWarp.State;

    public sealed partial class CounterState : State<CounterState>
    {
      public int Count { get; private set; }

      public override void Initialize() { }

      public static class AddActionSet
      {
        [CatalogAction(Description = "Add to the count.")]
        public sealed record Action(int Amount = 1) : IAction;
      }
    }
    """;

  public static string WithLeadingMethod(string source) =>
    source.Replace("  public int Count { get; private set; }", "  public int Count { get; private set; }\n\n  public string Describe() => \"counter\";");

  public static string WithLeadingProperty(string source) =>
    source.Replace("  public int Count { get; private set; }", "  public int Count { get; private set; }\n\n  public string Label { get; private set; } = \"counter\";");

  public static string WithChangedParameter(string source) =>
    source.Replace("Action(int Amount = 1)", "Action(int Amount = 1, bool Animate = false)");

  public const string PersistentState =
    """
    namespace App;

    using TimeWarp.Features.Persistence;
    using TimeWarp.State;

    [PersistentState(PersistentStateMethod.SessionStorage)]
    public sealed partial class WidgetState : State<WidgetState>
    {
      public int Size { get; private set; }

      public override void Initialize() { }
    }
    """;

  public static CSharpCompilation Both() =>
    GeneratorTestHost.CreateCompilation(ActionState).AddSyntaxTrees(GeneratorTestHost.Parse(PersistentState, "Widget.cs"), PersistenceGeneratorTestDriver.Request());

  public static GeneratorDriver ReplaceCounter(GeneratorDriver generatorDriver, CSharpCompilation compilationCSharpCompilation, Func<string, string> edit, out CSharpCompilation editedCSharpCompilation)
  {
    SyntaxTree syntaxTree = compilationCSharpCompilation.SyntaxTrees.First();
    editedCSharpCompilation = compilationCSharpCompilation.ReplaceSyntaxTree(syntaxTree, GeneratorTestHost.Parse(edit(ActionState), syntaxTree.FilePath));
    return generatorDriver.RunGenerators(editedCSharpCompilation);
  }
}

public class Should_Stay_Cached
{
  public static void Given_An_Equivalent_Tree_The_Clone_Error_Uses_The_Current_Tree()
  {
    string source = IncrementalSources.ActionState.Replace("int Count", "object Count");
    CSharpCompilation originalCSharpCompilation = GeneratorTestHost.CreateCompilation(source);
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(originalCSharpCompilation, new TimeWarpStateGenerator());
    SyntaxTree replacementSyntaxTree = GeneratorTestHost.Parse(source, "Host.cs");
    CSharpCompilation editedCSharpCompilation = originalCSharpCompilation.ReplaceSyntaxTree(originalCSharpCompilation.SyntaxTrees.Single(), replacementSyntaxTree);

    GeneratorRunResult generatorRunResult = generatorDriver.RunGenerators(editedCSharpCompilation).GetRunResult().Results.ShouldHaveSingleItem();
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.ClonePlan).ShouldBe([IncrementalStepRunReason.Unchanged]);
    Diagnostic diagnostic = generatorRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe(StateGeneratorDiagnostics.CloneUnsupportedId);
    diagnostic.Location.SourceTree.ShouldBeSameAs(replacementSyntaxTree);
  }

  public static void Given_Unrelated_File_Added()
  {
    CSharpCompilation compilationCSharpCompilation = IncrementalSources.Both();
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
    string[] first = GeneratorTestHost.GeneratedTexts(generatorDriver);
    first.ShouldContain(text => text.StartsWith(CatalogEmitter.HintName, StringComparison.Ordinal));
    first.ShouldContain(text => text.StartsWith(ManifestEmitter.HintName, StringComparison.Ordinal));
    first.ShouldContain(text => text.StartsWith(CloneEmitter.HintName, StringComparison.Ordinal));
    first.ShouldContain(text => text.Contains("_Persistence.g.cs"));
    first.ShouldContain(text => text.Contains("_Method.g.cs"));

    generatorDriver = generatorDriver.RunGenerators(compilationCSharpCompilation.AddSyntaxTrees(GeneratorTestHost.Parse(IncrementalSources.Unrelated, "Unrelated.cs")));

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.ShouldHaveSingleItem();
    foreach (string step in new[] { TrackingNames.Actions, TrackingNames.Persistence, TrackingNames.States, TrackingNames.Assembly, TrackingNames.ClonePlan })
      GeneratorTestHost.TrackedReasons(generatorRunResult, step).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason), step);

    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Graph).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached);
    foreach (string step in new[] { TrackingNames.EmitDispatch, TrackingNames.EmitPersistence, TrackingNames.EmitCatalog, TrackingNames.EmitManifest, TrackingNames.EmitClone })
      GeneratorTestHost.TrackedReasons(generatorRunResult, step).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached, step);

    GeneratorTestHost.OutputReasons(generatorRunResult).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached);
    GeneratorTestHost.GeneratedTexts(generatorDriver).ShouldBe(first);
  }

  public static void Given_Edit_Above_The_Action_In_The_Same_File()
  {
    CSharpCompilation compilationCSharpCompilation = IncrementalSources.Both();
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
    string[] first = GeneratorTestHost.GeneratedTexts(generatorDriver);

    generatorDriver = IncrementalSources.ReplaceCounter(generatorDriver, compilationCSharpCompilation, IncrementalSources.WithLeadingMethod, out _);

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.ShouldHaveSingleItem();
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Actions).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.States).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Graph).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached);
    GeneratorTestHost.OutputReasons(generatorRunResult).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached);
    GeneratorTestHost.GeneratedTexts(generatorDriver).ShouldBe(first);
  }
}

public class Should_Re_Emit_Only_What_Changed
{
  public static void Given_Action_Parameter_Changed()
  {
    CSharpCompilation compilationCSharpCompilation = IncrementalSources.Both();
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());

    generatorDriver = IncrementalSources.ReplaceCounter(generatorDriver, compilationCSharpCompilation, IncrementalSources.WithChangedParameter, out _);

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.ShouldHaveSingleItem();
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Actions).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Graph).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitDispatch).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitCatalog).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitManifest).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitPersistence).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitClone).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.OutputReasons(generatorRunResult).ShouldContain(IncrementalStepRunReason.Modified);

    string[] texts = GeneratorTestHost.GeneratedTexts(generatorDriver);
    texts.ShouldContain(text => text.Contains("bool Animate = false"));
    texts.ShouldContain(text => text.StartsWith(CatalogEmitter.HintName, StringComparison.Ordinal) && text.Contains("\"Animate\""));
    texts.ShouldContain(text => text.StartsWith(ManifestEmitter.HintName, StringComparison.Ordinal) && text.Contains("Animate"));
  }

  public static void Given_State_Property_Added_Re_Plans_The_Clone_Only()
  {
    CSharpCompilation compilationCSharpCompilation = IncrementalSources.Both();
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());

    generatorDriver = IncrementalSources.ReplaceCounter(generatorDriver, compilationCSharpCompilation, IncrementalSources.WithLeadingProperty, out _);

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.ShouldHaveSingleItem();
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.ClonePlan).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Graph).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitClone).ShouldContain(IncrementalStepRunReason.Modified);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitDispatch).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitPersistence).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitCatalog).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitManifest).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.OutputReasons(generatorRunResult).Count(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Modified).ShouldBe(1);
  }

  public static void Given_New_Persistent_State()
  {
    CSharpCompilation compilationCSharpCompilation = IncrementalSources.Both();
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());

    generatorDriver = generatorDriver.RunGenerators(compilationCSharpCompilation.AddSyntaxTrees(GeneratorTestHost.Parse(
      IncrementalSources.PersistentState.Replace("WidgetState", "GadgetState"), "Gadget.cs")));

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.ShouldHaveSingleItem();
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Persistence).ShouldContain(IncrementalStepRunReason.New);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitPersistence).ShouldContain(IncrementalStepRunReason.New);
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.EmitDispatch).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    generatorRunResult.GeneratedSources.Count(generatedSourceResult => generatedSourceResult.HintName.EndsWith("_Persistence.g.cs", StringComparison.Ordinal)).ShouldBe(2);
  }
}
