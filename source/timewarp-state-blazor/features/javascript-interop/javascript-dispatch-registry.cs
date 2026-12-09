#region Purpose
// The allow-list of request types that JavaScript may dispatch through JsonRequestHandler.
#endregion

#region Design
// Opt-in by explicit registration (AddJavaScriptDispatch(b => b.Allow<TAction>())), not by
// attribute or by [CatalogAction]:
// - The generic constraint (TAction : class, IAction) proves "is an action" at compile time,
//   so no analyzer and no runtime reflection scan are needed.
// - The action catalog is a user-facing palette/agent surface; JS dispatch is an interop
//   surface. Coupling them would expose every cataloged action to page script and force a
//   Description on purely technical interop actions.
// - An attribute would need a second source-generated registry for the same result.
//
// Names never reach Type.GetType. Each allowed type is indexed under its FullName,
// "FullName, AssemblyName", its AssemblyQualifiedName and an optional alias. Lookup tries the
// exact wire name, then the "FullName, AssemblyName" prefix of an assembly-qualified name, so
// the existing DispatchRequest("Ns.Type+Nested, Assembly, Version=…", …) call shape keeps
// working when the version differs.
//
// One instance per IServiceCollection: GetOrAdd finds the registered singleton instance so
// AddJavaScriptDispatch and AddTimeWarpState can run in any order. The registry is written during
// service registration only and read-only afterwards (not thread-safe to mutate).

// The request types that JavaScript may dispatch via timeWarpState.DispatchRequest.
// Populate it with ServiceCollectionExtensions.AddJavaScriptDispatch.
// Validate every name before adding any, so a collision leaves the registry unchanged.
// Resolves a wire name sent from JavaScript against the allow-list only.
// "Ns.Type+Nested, Assembly, Version=…, Culture=…, PublicKeyToken=…" → "Ns.Type+Nested, Assembly".
// Generic names contain nested brackets and commas; they only match exactly.
#endregion

namespace TimeWarp.Features.JavaScriptInterop;

public sealed class JavaScriptDispatchRegistry
{
  private readonly Dictionary<string, Type> TypesByName = new(StringComparer.Ordinal);

  public IReadOnlyCollection<Type> AllowedTypes => TypesByName.Values.Distinct().ToArray();

  internal void Add(Type requestType, string? alias = null)
  {
    ArgumentNullException.ThrowIfNull(requestType);
    if (requestType.IsAbstract || requestType.IsGenericTypeDefinition || requestType.FullName is null)
    {
      throw new ArgumentException($"'{requestType}' must be a concrete, closed type.", nameof(requestType));
    }

    if (alias is not null && string.IsNullOrWhiteSpace(alias))
      throw new ArgumentException("Alias must not be empty or whitespace.", nameof(alias));

    List<string> names = [requestType.FullName, $"{requestType.FullName}, {requestType.Assembly.GetName().Name}"];
    if (requestType.AssemblyQualifiedName is not null) names.Add(requestType.AssemblyQualifiedName);
    if (alias is not null) names.Add(alias);

    foreach (string name in names)
    {
      if (TypesByName.TryGetValue(name, out Type? existingType) && existingType != requestType)
      {
        throw new ArgumentException($"JavaScript dispatch name '{name}' is already allowed for '{existingType.FullName}'.", nameof(alias));
      }
    }

    foreach (string name in names) TypesByName[name] = requestType;
  }

  public bool TryResolve(string requestTypeName, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Type? requestType)
  {
    requestType = null;
    if (string.IsNullOrWhiteSpace(requestTypeName)) return false;

    string name = requestTypeName.Trim();
    if (TypesByName.TryGetValue(name, out requestType)) return true;

    if (name.Contains('[', StringComparison.Ordinal)) return false;

    string[] segments = name.Split(',', 3, StringSplitOptions.TrimEntries);
    if (segments.Length < 2) return false;

    return TypesByName.TryGetValue($"{segments[0]}, {segments[1]}", out requestType);
  }

  internal static JavaScriptDispatchRegistry GetOrAdd(IServiceCollection serviceCollection)
  {
    JavaScriptDispatchRegistry? javaScriptDispatchRegistry = serviceCollection
      .Where(serviceDescriptor => serviceDescriptor.ServiceType == typeof(JavaScriptDispatchRegistry))
      .Select(serviceDescriptor => serviceDescriptor.ImplementationInstance)
      .OfType<JavaScriptDispatchRegistry>()
      .FirstOrDefault();

    if (javaScriptDispatchRegistry is not null) return javaScriptDispatchRegistry;

    javaScriptDispatchRegistry = new JavaScriptDispatchRegistry();
    serviceCollection.AddSingleton(javaScriptDispatchRegistry);
    return javaScriptDispatchRegistry;
  }
}
