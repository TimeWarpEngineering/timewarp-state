#region Purpose
// Declared actions (task 160): an Action another generator emits under a state, declared with Mediator's
// GeneratedRequestPattern, gets State's dispatch method, catalog entry and manifest row (origin "declared"); and
// DeclaredActionFacts expands templates by Mediator 043's documented rules.
#endregion

#region Design
// The sibling generator and the State generator run in one driver (DeclaredSources.Run), so the State generator works
// from the declaration only, and the output compilation proves the emitted method and catalog bind to the Actions the
// sibling emitted. Without the sibling the same output is what TWS0015 reports (DeclaredActionAnalyzerTests).
// The template tests pin State's mirror of Mediator's expansion to the set Mediator 15.0.0-beta.10 documents on
// GeneratedRequestPatternAttribute: {Host}, {Contract}, {ContractType}; anything else, or an unmatched brace, fails.
#endregion

// ReSharper disable InconsistentNaming
namespace DeclaredAction_;

public class Should_Emit_For_Declared_Actions
{
  public static void Given_Sibling_Generator_The_Output_Compiles()
  {
    (_, Compilation compilation) = DeclaredSources.Run(DeclaredSources.Host);

    GeneratorTestHost.ShouldCompile(compilation);
  }

  public static void Given_Declaration_Emits_Dispatch_Method_That_Sends_The_Action()
  {
    (GeneratorDriver generatorDriver, _) = DeclaredSources.Run(DeclaredSources.Host);

    string method = DeclaredSources.Source(generatorDriver, "App.RoleState.CreateRoleActionSet_Method.g.cs").ShouldNotBeNull();
    method.ShouldContain("partial class RoleState");
    method.ShouldContain("internal async Task CreateRole(global::App.RoleState.CreateRoleActionSet.Action action, CancellationToken? externalCancellationToken = null)");
    method.ShouldContain("        await Sender.Send\n        (\n            action,\n");
    DeclaredSources.Source(generatorDriver, "App.RoleState.DeleteRoleActionSet_Method.g.cs").ShouldNotBeNull();
  }

  public static void Given_Declaration_Emits_Catalog_Entry_From_Contract_Attributes()
  {
    (GeneratorDriver generatorDriver, _) = DeclaredSources.Run(DeclaredSources.Host);

    string catalog = DeclaredSources.Source(generatorDriver, CatalogEmitter.HintName).ShouldNotBeNull();
    catalog.ShouldContain("name: \"Role.CreateRole\",");
    catalog.ShouldContain("description: \"Create a role.\",");
    catalog.ShouldContain("permissions: new string[] { \"roles.manage\" },");
    catalog.ShouldContain("actionType: typeof(global::App.RoleState.CreateRoleActionSet.Action),");
    catalog.ShouldContain("new global::TimeWarp.State.ActionCatalogParameter(\"action\", typeof(global::App.RoleState.CreateRoleActionSet.Action), true, null, null),");
    catalog.ShouldContain("return state.CreateRole(global::TimeWarp.State.ActionCatalogArguments.Get<global::App.RoleState.CreateRoleActionSet.Action>(\"Role.CreateRole\", arguments, 0, \"action\"), externalCancellationToken: cancellationToken);");
    catalog.ShouldContain("name: \"Role.DeleteRole\",");
    catalog.ShouldContain("description: \"\",");
  }

  public static void Given_Duplicate_Interface_Names_Only_One_Accessible_Candidate_Resolves()
  {
    const string Source = "namespace Contracts; public interface IQuery : TimeWarp.Mediator.IRequest<string> { }";
    CSharpCompilation visibleCSharpCompilation = GeneratorTestHost.CreateCompilation(Source, "Visible");
    CSharpCompilation hiddenCSharpCompilation = GeneratorTestHost.CreateCompilation(Source.Replace("public", "internal"), "Hidden");
    CSharpCompilation hostCSharpCompilation = GeneratorTestHost.CreateCompilation("").AddReferences(
      visibleCSharpCompilation.ToMetadataReference(), hiddenCSharpCompilation.ToMetadataReference());

    hostCSharpCompilation.GetTypeByMetadataName("Contracts.IQuery").ShouldBeNull();
    DeclaredActionFacts.ResponseName(hostCSharpCompilation, "Contracts.IQuery").ShouldBe("string");

    CSharpCompilation ambiguousCSharpCompilation = hostCSharpCompilation.AddReferences(
      GeneratorTestHost.CreateCompilation(Source, "AnotherVisible").ToMetadataReference());
    DeclaredActionFacts.ResponseName(ambiguousCSharpCompilation, "Contracts.IQuery").ShouldBeNull();
  }

  public static void Given_Declaration_Emits_Manifest_Rows()
  {
    (_, Compilation compilation) = DeclaredSources.Run(DeclaredSources.Host);

    StateManifestState stateManifestState = DeclaredSources.Manifest(compilation).States.ShouldHaveSingleItem();
    stateManifestState.Type.ShouldBe("App.RoleState");
    stateManifestState.Actions.Select(stateManifestAction => stateManifestAction.Name).ShouldBe(["CreateRoleActionSet.Action", "DeleteRoleActionSet.Action"]);

    StateManifestAction stateManifestAction = stateManifestState.Actions[0];
    stateManifestAction.Type.ShouldBe("App.RoleState+CreateRoleActionSet+Action");
    stateManifestAction.Method.ShouldBe("CreateRole");
    stateManifestAction.CatalogName.ShouldBe("Role.CreateRole");
    stateManifestAction.Origin.ShouldBe(StateManifestAction.DeclaredOrigin);
    stateManifestAction.IsDeclared.ShouldBeTrue();
    stateManifestAction.Handler.ShouldBe("App.RoleState+CreateRoleActionSet+Handler");
    stateManifestAction.Response.ShouldBe("App.CreateRole.Response");
    stateManifestAction.Parameters.ShouldBe([new StateManifestParameter("action", "App.RoleState.CreateRoleActionSet.Action", null, true)]);

    StateManifestAction deleteStateManifestAction = stateManifestState.Actions[1];
    deleteStateManifestAction.Origin.ShouldBe(StateManifestAction.DeclaredOrigin);
    deleteStateManifestAction.Response.ShouldBeNull();
  }

  public static void Given_Derived_Attribute_With_Const_Templates()
  {
    const string Source =
      """
      namespace App
      {
        using TimeWarp.Mediator;
        using TimeWarp.State;

        public sealed class ContractStateAttribute(params System.Type[] contracts) : GeneratedRequestPatternAttribute(contracts)
        {
          public const string RequestTypeName = "{Host}.{Contract}ActionSet.Action";
          public const string HandlerTypeName = "{Host}.{Contract}ActionSet.Handler";
          public const string RequestInterfaceName = "TimeWarp.Mediator.IAction";
        }

        // The sibling also emits CreateRoleActionSet, which this test does not declare.
        public static class CreateRole { public sealed class Response { } }

        public static class DeleteRole { }

        [ContractState(typeof(DeleteRole))]
        public sealed partial class RoleState : State<RoleState>
        {
          public override void Initialize() { }
        }
      }
      """;

    (GeneratorDriver generatorDriver, Compilation compilation) = DeclaredSources.Run(Source);

    DeclaredSources.Source(generatorDriver, "App.RoleState.DeleteRoleActionSet_Method.g.cs").ShouldNotBeNull();
    DeclaredSources.Manifest(compilation).States.ShouldHaveSingleItem().Actions.ShouldHaveSingleItem().IsDeclared.ShouldBeTrue();
    GeneratorTestHost.ShouldCompile(compilation);
  }
}

public class Should_Not_Emit_For_Declared_Actions
{
  public static void Given_The_Action_Is_Written_In_Source()
  {
    const string Source =
      """
      namespace App
      {
        using TimeWarp.Mediator;
        using TimeWarp.State;

        public static class DeleteRole { }

        [GeneratedRequestPattern("{Host}.{Contract}ActionSet.Action", "{Host}.{Contract}ActionSet.Handler", "TimeWarp.Mediator.IAction", typeof(DeleteRole))]
        public sealed partial class RoleState : State<RoleState>
        {
          public override void Initialize() { }

          public static class DeleteRoleActionSet
          {
            public sealed class Action : IAction { }
          }
        }
      }
      """;

    (GeneratorDriver generatorDriver, Compilation compilation) = DeclaredSources.Run(Source, sibling: null);

    DeclaredSources.Source(generatorDriver, "App.RoleState.DeleteRoleActionSet_Method.g.cs").ShouldNotBeNull().ShouldContain("new DeleteRoleActionSet.Action()");
    StateManifestAction stateManifestAction = DeclaredSources.Manifest(compilation).States.ShouldHaveSingleItem().Actions.ShouldHaveSingleItem();
    stateManifestAction.Origin.ShouldBe(StateManifestAction.SourceOrigin);
    GeneratorTestHost.ShouldCompile(compilation);
  }

  public static void Given_Request_Not_Under_A_State()
  {
    const string Source =
      """
      namespace App
      {
        using TimeWarp.Mediator;
        using TimeWarp.State;

        public static class DeleteRole { }

        [GeneratedRequestPattern("{ContractType}.Command", "{ContractType}.Handler", "TimeWarp.Mediator.IAction", typeof(DeleteRole))]
        public sealed partial class RoleState : State<RoleState>
        {
          public override void Initialize() { }
        }
      }
      """;

    (GeneratorDriver generatorDriver, Compilation compilation) = DeclaredSources.Run(Source, sibling: null);

    GeneratorTestHost.Sources(generatorDriver).ShouldNotContain(generatedSourceResult => generatedSourceResult.HintName.EndsWith("_Method.g.cs", StringComparison.Ordinal));
    DeclaredSources.Manifest(compilation).States.ShouldHaveSingleItem().Actions.ShouldBeEmpty();
  }

  public static void Given_The_State_Already_Has_The_Method()
  {
    const string Source =
      """
      namespace App
      {
        using TimeWarp.Mediator;
        using TimeWarp.State;

        public static class DeleteRole { }

        [GeneratedRequestPattern("{Host}.{Contract}ActionSet.Action", "{Host}.{Contract}ActionSet.Handler", "TimeWarp.Mediator.IAction", typeof(DeleteRole))]
        public sealed partial class RoleState : State<RoleState>
        {
          public override void Initialize() { }

          public System.Threading.Tasks.Task DeleteRole(string name) => System.Threading.Tasks.Task.CompletedTask;
        }
      }
      """;

    (GeneratorDriver generatorDriver, Compilation compilation) = DeclaredSources.Run(Source, sibling: null);

    DeclaredSources.Source(generatorDriver, "App.RoleState.DeleteRoleActionSet_Method.g.cs").ShouldBeNull();
    DeclaredSources.Source(generatorDriver, CatalogEmitter.HintName).ShouldBeNull();
    StateManifestAction stateManifestAction = DeclaredSources.Manifest(compilation).States.ShouldHaveSingleItem().Actions.ShouldHaveSingleItem();
    stateManifestAction.Method.ShouldBe("DeleteRole");
    stateManifestAction.CatalogName.ShouldBeNull();
  }
}

public class Should_Expand_Templates_Like_Mediator
{
  public static void Given_The_Documented_Placeholders()
  {
    DeclaredActionFacts.TryExpand("{Host}.{Contract}ActionSet.Action", "App.RoleState", "CreateRole", "App.Contracts.CreateRole", out string request)
      .ShouldBeTrue();
    request.ShouldBe("App.RoleState.CreateRoleActionSet.Action");

    DeclaredActionFacts.TryExpand("TimeWarp.Mediator.IRequest<{ContractType}.Response>", "App.RoleState", "CreateRole", "App.Contracts.CreateRole", out string response)
      .ShouldBeTrue();
    response.ShouldBe("TimeWarp.Mediator.IRequest<App.Contracts.CreateRole.Response>");
  }

  public static void Given_Unknown_Placeholder_Or_Unmatched_Brace_Or_Generic_Host()
  {
    DeclaredActionFacts.TryExpand("{Host}.{Name}ActionSet.Action", "App.RoleState", "CreateRole", "App.CreateRole", out _).ShouldBeFalse();
    DeclaredActionFacts.TryExpand("{Host.Action", "App.RoleState", "CreateRole", "App.CreateRole", out _).ShouldBeFalse();
    DeclaredActionFacts.TryExpand("Host}.Action", "App.RoleState", "CreateRole", "App.CreateRole", out _).ShouldBeFalse();
    DeclaredActionFacts.TryExpand("{Host}.Action", null, "CreateRole", "App.CreateRole", out _).ShouldBeFalse();
  }

  public static void Given_Dotted_Name_Checks()
  {
    DeclaredActionFacts.IsDottedTypeName("global::App.RoleState.CreateRoleActionSet.Action").ShouldBeTrue();
    DeclaredActionFacts.IsDottedTypeName("App.RoleState<int>.Action").ShouldBeFalse();
    DeclaredActionFacts.IsDottedTypeName("").ShouldBeFalse();
  }
}

public class Should_Read_Declared_Manifest_Fields
{
  public static void Given_Origin_Handler_And_Response()
  {
    StateManifestAction stateManifestAction = StateManifest.Parse
    (
      """{"version":1,"assembly":"A","states":[{"type":"A.S","name":"S","actions":[{"type":"A.S+XActionSet+Action","name":"XActionSet.Action","origin":"declared","handler":"A.S+XActionSet+Handler","response":"A.X.Response"}]}]}"""
    ).States.ShouldHaveSingleItem().Actions.ShouldHaveSingleItem();

    stateManifestAction.IsDeclared.ShouldBeTrue();
    stateManifestAction.Handler.ShouldBe("A.S+XActionSet+Handler");
    stateManifestAction.Response.ShouldBe("A.X.Response");
  }

  public static void Given_No_Origin_Reads_As_Source()
  {
    StateManifestAction stateManifestAction = StateManifest.Parse
    (
      """{"version":1,"assembly":"A","states":[{"type":"A.S","name":"S","actions":[{"type":"A.S+XActionSet+Action","name":"XActionSet.Action"}]}]}"""
    ).States.ShouldHaveSingleItem().Actions.ShouldHaveSingleItem();

    stateManifestAction.Origin.ShouldBe(StateManifestAction.SourceOrigin);
    stateManifestAction.IsDeclared.ShouldBeFalse();
    stateManifestAction.Handler.ShouldBeNull();
    stateManifestAction.Response.ShouldBeNull();
  }
}

public class Should_Keep_Declared_Step_Cached
{
  public static void Given_Unrelated_File_Added()
  {
    CSharpCompilation compilationCSharpCompilation = GeneratorTestHost.CreateCompilation(DeclaredSources.Host, "Declared.Tests");
    (GeneratorDriver generatorDriver, _, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
    string[] first = GeneratorTestHost.GeneratedTexts(generatorDriver);

    generatorDriver = generatorDriver.RunGenerators(compilationCSharpCompilation.AddSyntaxTrees(GeneratorTestHost.Parse("namespace App; public sealed class Unrelated { }", "Unrelated.cs")));

    GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results.ShouldHaveSingleItem();
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Declared).ShouldAllBe(incrementalStepRunReason => GeneratorTestHost.IsCachedOrUnchanged(incrementalStepRunReason));
    GeneratorTestHost.TrackedReasons(generatorRunResult, TrackingNames.Graph).ShouldAllBe(incrementalStepRunReason => incrementalStepRunReason == IncrementalStepRunReason.Cached);
    GeneratorTestHost.GeneratedTexts(generatorDriver).ShouldBe(first);
  }
}
