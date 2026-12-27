#region Purpose
// Architecture policy for states: named *State, public and sealed, and [PersistentState] states have a [JsonConstructor].
#endregion

#region Design
// public so states can ship in separate assemblies; sealed so extension goes through abstract bases. The
// JSON constructor supports persistence deserialization. TWS0009 checks DI construction.
#endregion

namespace TimeWarp.State.Policies;

public static partial class Policies
{
  
  public static PolicyDefinition CreateStatePolicy(params Assembly[] assemblies)
  {
    HaveJsonConstructor haveJsonConstructor = new();
    
    return Policy.Define("TimeWarp State Policy", "See https://timewarpengineering.github.io/timewarp-architecture/")
      .For(Types.InAssemblies(assemblies))
      .Add
      (
        types => types
          .That()
          .Inherit(typeof(State<>))
          .And()
          .AreNotAbstract()
          .Should()
          .HaveNameEndingWith("State"),
        "suffix State",
        "State filenames should be suffixed with `State`."
      )
      .Add
      (
        types => types
          .That()
          .Inherit(typeof(State<>))
          .And()
          .AreNotAbstract()
          .Should()
          .BePublic(),
        "public State",
        "States should be public. This allows for them to be packaged in separate assemblies. And their methods can be called from other assemblies."
      )
      .Add
      (
        types => types
          .That()
          .Inherit(typeof(State<>))
          .And()
          .AreNotAbstract()
          .Should()
          .BeSealed(),
        "sealed State",
        "States should be sealed. If they were to be extended, they should be made abstract."
      )
      .Add
      (
        types => types
          .That()
          .Inherit(typeof(State<>))
          .And()
          .AreNotAbstract()
          .And()
          .HaveCustomAttribute(typeof(PersistentStateAttribute))
          .Should()
          .MeetCustomRule(haveJsonConstructor),
        "PersistentState requires JsonConstructor",
        "States with [PersistentState] attribute must have a constructor marked with [JsonConstructor] for proper deserialization of persisted state."
      );
  }
}
