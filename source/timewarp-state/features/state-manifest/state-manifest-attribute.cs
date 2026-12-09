#region Purpose
// Assembly attribute the State generator applies with the assembly's State manifest JSON.
#endregion

#region Design
// Public and concrete, so two readers work. At runtime, StateManifest.FromAssembly reads the attribute instance, which
// needs no member reflection and stays AOT and trim safe. An analyzer in a consuming project reads the constructor
// arguments from metadata (AttributeData on the referenced assembly symbol), for example an architecture coverage
// check. The generator emits it in TimeWarp.State.StateManifest.g.cs, only when an assembly declares a state.
#endregion

namespace TimeWarp.State;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class StateManifestAttribute : Attribute
{
  public StateManifestAttribute(int version, string json)
  {
    Version = version;
    Json = json;
  }

  public int Version { get; }

  public string Json { get; }
}
