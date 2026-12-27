#region Purpose
// Persistence Load (TimeWarpStateGenerator, PersistenceEmitter): nested TWSG001, unique hint names, top-level Load() emit.
#endregion

#region Design
// Inline source is run through PersistenceGeneratorTestDriver. Tests check generator diagnostics (TWSG001, and no
// SG001 crash) and generated hint names and text.
#endregion

namespace PersistenceStateSourceGenerator_;

public class Should_Report_TWSG001_For_Nested_PersistentState
{
  public static void Given_Nested_Class_With_PersistentState()
  {
    const string Source =
      """
      namespace App;
      using TimeWarp.Features.Persistence;

      public class Outer
      {
        [PersistentState(PersistentStateMethod.LocalStorage)]
        public class NestedWidgetState
        {
        }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = PersistenceGeneratorTestDriver.Run(Source);

    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe(StateGeneratorDiagnostics.NestedPersistentStateId);
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage().ShouldContain("NestedWidgetState");
    PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldBeEmpty();
  }
}

public class Should_Not_Throw_When_Two_Nested_Types_Share_A_Simple_Name
{
  public static void Given_Two_Nested_WidgetState_In_Same_Namespace()
  {
    const string Source =
      """
      namespace App;
      using TimeWarp.Features.Persistence;

      public class OuterA
      {
        [PersistentState(PersistentStateMethod.LocalStorage)]
        public class WidgetState
        {
        }
      }

      public class OuterB
      {
        [PersistentState(PersistentStateMethod.LocalStorage)]
        public class WidgetState
        {
        }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = Should.NotThrow(() => PersistenceGeneratorTestDriver.Run(Source));

    generatorDriverRunResult.Diagnostics.Select(diagnostic => diagnostic.Id).ShouldAllBe(id => id == StateGeneratorDiagnostics.NestedPersistentStateId);
    generatorDriverRunResult.Diagnostics.Length.ShouldBe(2);
    PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldBeEmpty();
    generatorDriverRunResult.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "SG001");
  }
}

public class Should_Emit_Load_For_Top_Level_PersistentState
{
  public static void Given_Top_Level_Class()
  {
    const string Source =
      """
      namespace App;
      using TimeWarp.Features.Persistence;

      [PersistentState(PersistentStateMethod.LocalStorage)]
      public partial class WidgetState : TimeWarp.State.State<WidgetState>
      {
        public override void Initialize() { }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = PersistenceGeneratorTestDriver.Run(Source);

    generatorDriverRunResult.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == StateGeneratorDiagnostics.NestedPersistentStateId);
    generatorDriverRunResult.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "SG001");
    GeneratedSourceResult generatedSourceResult = PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldHaveSingleItem();
    generatedSourceResult.HintName.ShouldBe("App.WidgetState_Persistence.g.cs");
    generatedSourceResult.SourceText.ToString().ShouldContain("\npartial class WidgetState");
    generatedSourceResult.SourceText.ToString().ShouldContain("LoadPersistentStateRequest");
  }
}

public class Should_Use_Containing_Types_In_Hint_Names
{
  public static void Given_Top_Level_And_Nested_Share_Simple_Name()
  {
    const string Source =
      """
      namespace App;
      using TimeWarp.Features.Persistence;

      [PersistentState(PersistentStateMethod.LocalStorage)]
      public partial class WidgetState : TimeWarp.State.State<WidgetState>
      {
        public override void Initialize() { }
      }

      public class Outer
      {
        [PersistentState(PersistentStateMethod.LocalStorage)]
        public class WidgetState
        {
        }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = Should.NotThrow(() => PersistenceGeneratorTestDriver.Run(Source));

    generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem().Id.ShouldBe(StateGeneratorDiagnostics.NestedPersistentStateId);
    GeneratedSourceResult generatedSourceResult = PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldHaveSingleItem();
    generatedSourceResult.HintName.ShouldBe("App.WidgetState_Persistence.g.cs");
    generatedSourceResult.SourceText.ToString().ShouldContain("\npartial class WidgetState");
  }
}

public class Should_Validate_Persistence_Load
{
  private static string State(string members) =>
    $$"""
    using Persist = TimeWarp.Features.Persistence.PersistentStateAttribute;
    using TimeWarp.Features.Persistence;

    [Persist(PersistentStateMethod.LocalStorage)]
    public sealed partial class WidgetState : TimeWarp.State.State<WidgetState>
    {
      public override void Initialize() { }
      {{members}}
    }
    """;

  public static void Given_Unrelated_Attribute()
  {
    GeneratorDriverRunResult generatorDriverRunResult = PersistenceGeneratorTestDriver.Run(
      """
      namespace Other;
      public sealed class PersistentStateAttribute : System.Attribute { }
      [PersistentState]
      public class WidgetState { }
      """);

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldBeEmpty();
  }

  public static void Given_Alias_And_Distinct_Overloads()
  {
    GeneratorDriverRunResult generatorDriverRunResult = PersistenceGeneratorTestDriver.Run(State(
      """
      public void Load(string name) { }
      public static class LoadActionSet { public sealed class Action(int id) : TimeWarp.Mediator.IAction; }
      """));

    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldHaveSingleItem();
    generatorDriverRunResult.Results[0].GeneratedSources.ShouldContain(generatedSourceResult => generatedSourceResult.HintName.EndsWith("_Method.g.cs", StringComparison.Ordinal));
  }

  public static void Given_Missing_Plus_Request() =>
    AssertFailure("", "LoadPersistentStateRequest", includeRequest: false);

  public static void Given_Hand_Written_Load() =>
    AssertFailure("public void Load(System.Threading.CancellationToken? token) { }", "conflicts");

  public static void Given_Load_Property() =>
    AssertFailure("public int Load => 0;", "conflicts");

  public static void Given_Load_Dispatch() =>
    AssertFailure("public static class LoadActionSet { public sealed record Action : TimeWarp.Mediator.IAction; }", "conflicts");

  private static void AssertFailure(string members, string reason, bool includeRequest = true)
  {
    GeneratorDriverRunResult generatorDriverRunResult = PersistenceGeneratorTestDriver.Run(State(members), includeRequest);
    Diagnostic diagnostic = generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe(StateGeneratorDiagnostics.CannotGenerateMemberId);
    diagnostic.GetMessage().ShouldContain("WidgetState.Load");
    diagnostic.GetMessage().ShouldContain(reason);
    PersistenceGeneratorTestDriver.Loads(generatorDriverRunResult).ShouldBeEmpty();
  }
}
