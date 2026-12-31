#region Purpose
// Holds the per-assembly state DI registrations the clone source generator emits.
#endregion

#region Design
// Each compilation that contains a registerable State<T> emits one module initializer. The initializer stores a
// delegate under that assembly. AddTimeWarpState applies the delegates for TimeWarpStateOptions.Assemblies.
// The delegate calls TryAddTransient<T> with a closed factory for each concrete state. The factory calls
// the constructor directly so the trimmer can see it. TryAdd preserves existing host registrations.
// An assembly with no generated states contributes nothing. Apply runs each assembly's module
// constructor first, because ECMA-335 does not guarantee the module initializer has run until code in the module executes.
#endregion

namespace TimeWarp.State;

public static class StateRegistrationRegistry
{
  private static readonly object Gate = new();
  private static volatile ImmutableDictionary<Assembly, Action<IServiceCollection>> Registrars =
    ImmutableDictionary<Assembly, Action<IServiceCollection>>.Empty;

  public static void Register(Assembly assembly, Action<IServiceCollection> register)
  {
    ArgumentNullException.ThrowIfNull(assembly);
    ArgumentNullException.ThrowIfNull(register);
    lock (Gate)
    {
      Registrars = Registrars.SetItem(assembly, register);
    }
  }

  internal static void Apply(IServiceCollection serviceCollection, IEnumerable<Assembly> assemblies)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(assemblies);
    foreach (Assembly assembly in assemblies)
    {
      System.Runtime.CompilerServices.RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
      ImmutableDictionary<Assembly, Action<IServiceCollection>> registrars = Registrars;
      if (registrars.TryGetValue(assembly, out Action<IServiceCollection>? register))
      {
        register(serviceCollection);
      }
    }
  }
}
