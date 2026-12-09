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

      public class Outer
      {
        [PersistentState]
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
    generatorDriverRunResult.Results[0].GeneratedSources.ShouldBeEmpty();
  }
}

public class Should_Not_Throw_When_Two_Nested_Types_Share_A_Simple_Name
{
  public static void Given_Two_Nested_WidgetState_In_Same_Namespace()
  {
    const string Source =
      """
      namespace App;

      public class OuterA
      {
        [PersistentState]
        public class WidgetState
        {
        }
      }

      public class OuterB
      {
        [PersistentState]
        public class WidgetState
        {
        }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = Should.NotThrow(() => PersistenceGeneratorTestDriver.Run(Source));

    generatorDriverRunResult.Diagnostics.Select(diagnostic => diagnostic.Id).ShouldAllBe(id => id == StateGeneratorDiagnostics.NestedPersistentStateId);
    generatorDriverRunResult.Diagnostics.Length.ShouldBe(2);
    generatorDriverRunResult.Results[0].GeneratedSources.ShouldBeEmpty();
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

      [PersistentState]
      public partial class WidgetState
      {
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = PersistenceGeneratorTestDriver.Run(Source);

    generatorDriverRunResult.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == StateGeneratorDiagnostics.NestedPersistentStateId);
    generatorDriverRunResult.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "SG001");
    GeneratedSourceResult generatedSourceResult = generatorDriverRunResult.Results[0].GeneratedSources.ShouldHaveSingleItem();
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

      [PersistentState]
      public partial class WidgetState
      {
      }

      public class Outer
      {
        [PersistentState]
        public class WidgetState
        {
        }
      }
      """;

    GeneratorDriverRunResult generatorDriverRunResult = Should.NotThrow(() => PersistenceGeneratorTestDriver.Run(Source));

    generatorDriverRunResult.Diagnostics.ShouldHaveSingleItem().Id.ShouldBe(StateGeneratorDiagnostics.NestedPersistentStateId);
    GeneratedSourceResult generatedSourceResult = generatorDriverRunResult.Results[0].GeneratedSources.ShouldHaveSingleItem();
    generatedSourceResult.HintName.ShouldBe("App.WidgetState_Persistence.g.cs");
    generatedSourceResult.SourceText.ToString().ShouldContain("\npartial class WidgetState");
  }
}
