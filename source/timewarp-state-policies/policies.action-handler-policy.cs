#region Purpose
// Architecture policy for action handlers: nested in their state, and sealed (or public sealed).
#endregion

#region Design
// requirePublicHandlers picks public sealed for libraries such as Plus, because the host's generated mediator code
// references them by concrete type. App handlers only need sealed and may stay internal. Partial Policies class,
// one file per policy.

// Creates the TimeWarp Action Handler Policy.
// When true, Handlers must be `public sealed` (for libraries whose generated mediator code in the
// consuming host references them by concrete type, e.g. TimeWarp.State.Plus). When false, Handlers
// need only be `sealed`; they may stay internal because app handlers resolve inside the host assembly.
// The assemblies to evaluate the policy against.
#endregion

namespace TimeWarp.State.Policies;

public static partial class Policies
{
  public static PolicyDefinition CreateActionHandlerPolicy(params Assembly[] assemblies) =>
    CreateActionHandlerPolicy(requirePublicHandlers: true, assemblies);

  public static PolicyDefinition CreateActionHandlerPolicy(bool requirePublicHandlers, params Assembly[] assemblies)
  {
    BeNestedInStateCustomRule beNestedInStateCustomRule = new();
    PolicyDefinition policyDefinition = Policy.Define("TimeWarp Action Handler Policy", "See https://timewarpengineering.github.io/timewarp-architecture/")
      .For(Types.InAssemblies(assemblies))
      .Add
      (
        types => types
          .That()
          .Inherit(typeof(TimeWarp.Mediator.ActionHandler<>))
          .And()
          .AreNotAbstract()
          .Should()
          .MeetCustomRule(beNestedInStateCustomRule),
        "Nest Handlers",
        "Action Handlers must be nested in the State they act upon."
      );

    if (requirePublicHandlers)
    {
      policyDefinition = policyDefinition.Add
      (
        types => types
          .That()
          .Inherit(typeof(TimeWarp.Mediator.ActionHandler<>))
          .And()
          .AreNotAbstract()
          .Should()
          .BeSealed().And().BePublic(),
        "public sealed Handler",
        "Handlers shipped in a referenced library (e.g. TimeWarp.State.Plus) must be `public sealed`: the consuming host's TimeWarp.Mediator generated code references them by concrete type."
      );
    }
    else
    {
      policyDefinition = policyDefinition.Add
      (
        types => types
          .That()
          .Inherit(typeof(TimeWarp.Mediator.ActionHandler<>))
          .And()
          .AreNotAbstract()
          .Should()
          .BeSealed(),
        "sealed Handler",
        "Handler should be `sealed`. App handlers resolve inside the host assembly and may stay internal."
      );
    }

    return policyDefinition;
  }
}
