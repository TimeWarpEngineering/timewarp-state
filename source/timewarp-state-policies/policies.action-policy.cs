#region Purpose
// Architecture policy for actions: named Action, nested in an ActionSet inside their state, and public sealed.
#endregion

#region Design
// public sealed because the Mediator source generator registers actions across assemblies. Partial Policies class,
// one file per policy.

// TODO: Action and Handler should be in the same file which should be named `<State>.<MethodName>.cs` and located in a `Actions` folder.
#endregion

namespace TimeWarp.State.Policies;

public static partial class Policies
{
  
  
  public static PolicyDefinition CreateActionPolicy(params Assembly[] assemblies)
  {
    BeNestedInStateCustomRule beNestedInStateCustomRule = new();
    BeNestedInActionSetCustomRule beNestedInActionSetCustomRule = new();
    
    return Policy.Define("TimeWarp Action Policy", "See https://timewarpengineering.github.io/timewarp-architecture/")
      .For(Types.InAssemblies(assemblies))
      .Add
      (
        types => types
          .That()
          .ImplementInterface(typeof(IAction))
          .And()
          .AreNotInterfaces()
          .Should()
          .HaveName("Action"),
        "Action Naming", 
        "Actions must be named Action."
      )
      .Add
      (
        types => types
          .That()
          .ImplementInterface(typeof(IAction))
          .And()
          .AreNotInterfaces()
          .Should()
          .MeetCustomRule(beNestedInActionSetCustomRule),
        "Action Nesting", 
        "Actions must be nested in a class with suffix of 'ActionSet'."
      )
      .Add
      (
        types => types
          .That()
          .ImplementInterface(typeof(IAction))
          .And()
          .AreNotInterfaces()
          .Should()
          .MeetCustomRule(beNestedInStateCustomRule),
        "Action Nesting", 
        "Actions must be nested in the State they act upon."
      )
      .Add
      (
        types => types
          .That()
          .ImplementInterface(typeof(IAction))
          .And()
          .AreNotInterfaces()
          .Should()
          .BeSealed()
          .And()
          .BePublic(),
        "Action class Modifiers",
        "Actions should be `public sealed` (Mediator's source generator registers them cross-assembly)."
      );
  }
}
