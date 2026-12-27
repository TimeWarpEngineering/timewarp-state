#region Purpose
// Symbol facts about TimeWarp.State states, shared as linked source by the State generator and the State analyzers.
#endregion

#region Design
// One copy of the rules both sides need, so the analyzer and the generator cannot drift (task 140 warned against
// Mediator's two graph builders). The analyzer project compiles this file through <Compile Include ... Link>, so it
// must build in both assemblies: only the global usings both projects share, no generator-only types, internal visibility.
// Symbols are compared by OriginalDefinition with SymbolEqualityComparer, not by name, so look-alike types in other
// namespaces do not match.
// FullMetadataName is the runtime Type.FullName shape (namespace, containing types joined with '+', arity suffix),
// which is how the State manifest names types so DevTools can match them to live types and spans.

// True when type is State<T> or inherits from it.
// True when a base type of type (not the type itself) is State<T>.
// Type names from type up to, not including, stopAt, joined with '.'.
// The same name TimeWarp.State.Telemetry puts in the timewarp.state.action span tag.
#endregion

namespace TimeWarp.State.Facts;

internal static class StateSymbolFacts
{
  public const string StateMetadataName = "TimeWarp.State.State`1";
  public const string StateInterfaceMetadataName = "TimeWarp.State.IState";

  public static string RemoveActionSetSuffix(string name) =>
    name.EndsWith("ActionSet", StringComparison.Ordinal) ? name.Substring(0, name.Length - "ActionSet".Length) : name;

  public static bool IsPartial(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.DeclaringSyntaxReferences.Length > 0
    && namedTypeSymbol.DeclaringSyntaxReferences.All(syntaxReference =>
      syntaxReference.GetSyntax() is TypeDeclarationSyntax typeDeclarationSyntax
      && typeDeclarationSyntax.Modifiers.Any(modifierSyntaxToken => modifierSyntaxToken.IsKind(SyntaxKind.PartialKeyword)));

  public static INamedTypeSymbol? GetTimeWarpStateType(Compilation compilation) =>
    compilation.GetTypeByMetadataName(StateMetadataName);

  public static bool IsTimeWarpState(INamedTypeSymbol? namedTypeSymbol, INamedTypeSymbol timeWarpStateTypeNamedTypeSymbol) =>
    namedTypeSymbol is not null
    && SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition, timeWarpStateTypeNamedTypeSymbol);

  public static bool InheritsFromTimeWarpState(INamedTypeSymbol? namedTypeSymbol, INamedTypeSymbol timeWarpStateTypeNamedTypeSymbol)
    => FindTimeWarpState(namedTypeSymbol, timeWarpStateTypeNamedTypeSymbol) is not null;

  private static INamedTypeSymbol? FindTimeWarpState(INamedTypeSymbol? namedTypeSymbol, INamedTypeSymbol timeWarpStateTypeNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (IsTimeWarpState(currentNamedTypeSymbol, timeWarpStateTypeNamedTypeSymbol))
        return currentNamedTypeSymbol;
    }

    return null;
  }

  public static bool DerivesFromTimeWarpState(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol timeWarpStateTypeNamedTypeSymbol) =>
    DerivesFromTimeWarpState(namedTypeSymbol, timeWarpStateTypeNamedTypeSymbol, out _);

  public static bool DerivesFromTimeWarpState
  (
    INamedTypeSymbol namedTypeSymbol,
    INamedTypeSymbol timeWarpStateTypeNamedTypeSymbol,
    out ITypeSymbol? stateTypeSymbol
  )
  {
    stateTypeSymbol = FindTimeWarpState(namedTypeSymbol.BaseType, timeWarpStateTypeNamedTypeSymbol)?.TypeArguments[0];
    return stateTypeSymbol is not null;
  }

  public static bool ImplementsState(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol stateInterfaceNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol candidateNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (SymbolEqualityComparer.Default.Equals(candidateNamedTypeSymbol, stateInterfaceNamedTypeSymbol))
        return true;
    }

    return false;
  }

  public static string FullMetadataName(INamedTypeSymbol namedTypeSymbol)
  {
    List<string> names = [];
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
      names.Insert(0, currentNamedTypeSymbol.MetadataName);

    string typeName = string.Join("+", names);
    return namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString() + "." + typeName
      : typeName;
  }

  public static string NestedName(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol? stopAtNamedTypeSymbol)
  {
    List<string> names = [];
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null && !SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, stopAtNamedTypeSymbol); currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
      names.Insert(0, currentNamedTypeSymbol.MetadataName);

    return string.Join(".", names);
  }
}
