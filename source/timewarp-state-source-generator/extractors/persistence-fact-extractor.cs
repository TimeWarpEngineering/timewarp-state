#region Purpose
// Turns one `[PersistentState]` class declaration into an equatable PersistenceFact: the Load model, or TWSG001 or
// TWSG003, plus the persistence method the manifest reports.
#endregion

#region Design
// The rules are the pre-142 persistence generator's, moved here unchanged. The golden tests pin them.
// Discovery stays a syntax match on the attribute name (no semantic attribute check), so nothing that matched
// before stops matching. It accepts `PersistentState`, `PersistentStateAttribute`, and either one qualified.
// Nested [PersistentState] is unsupported. Policies nest actions in states, not states in types, so the extractor
// reports TWSG001 and emits nothing, instead of building a containing-type partial chain.
// The rest is semantic. Namespace and type parameters come from the symbol, so a global-namespace or generic state
// gets a partial that merges. Success facts carry no location. Failures carry an equatable LocationInfo.
// Method is the PersistentStateMethod member name from the bound attribute. It is null when the attribute does not
// bind, for example in a compilation without TimeWarp.State, where only the syntax match runs.
//
// Analyzer contract:
// | Assumption                                                     | Guard                                           |
// |----------------------------------------------------------------|-------------------------------------------------|
// | the [PersistentState] type is top level                        | generator: TWSG001                              |
// | the type is partial                                            | generator: TWSG003 (was CS0260)                 |
// | the type derives from State<T> (Sender, CancellationToken)     | generator: TWSG003 when State<T> is referenced  |
// | the attribute is TimeWarp's [PersistentState]                  | none: name match by design (non-breaking)       |
// | AttributeUsage(Class) keeps it off structs and records structs | the compiler (CS0592)                           |

// The PersistentStateMethod member name (SessionStorage, LocalStorage) from the bound attribute's first argument.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class PersistenceFactExtractor
{
  public static bool IsCandidateSyntax(SyntaxNode syntaxNode)
  {
    if (syntaxNode is not ClassDeclarationSyntax { AttributeLists.Count: > 0 } classDeclarationSyntax)
      return false;

    return classDeclarationSyntax.AttributeLists
      .SelectMany(attributeListSyntax => attributeListSyntax.Attributes)
      .Any(attributeSyntax => IsPersistentStateName(attributeSyntax.Name.ToString()));
  }

  internal static bool IsPersistentStateName(string name) =>
    name is "PersistentState" or "PersistentStateAttribute"
    || name.EndsWith(".PersistentState", StringComparison.Ordinal)
    || name.EndsWith(".PersistentStateAttribute", StringComparison.Ordinal)
    || name.EndsWith("::PersistentState", StringComparison.Ordinal)
    || name.EndsWith("::PersistentStateAttribute", StringComparison.Ordinal);

  public static PersistenceFact? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    ClassDeclarationSyntax classDeclarationSyntax = (ClassDeclarationSyntax)generatorSyntaxContext.Node;
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(classDeclarationSyntax, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return null;

    string stateKey = StateSymbolFacts.FullMetadataName(namedTypeSymbol);
    string? method = GetMethod(namedTypeSymbol);
    string className = classDeclarationSyntax.Identifier.Text;
    LocationInfo? locationInfo = LocationInfo.From(classDeclarationSyntax.Identifier.GetLocation());

    if (namedTypeSymbol.ContainingType is not null)
    {
      return new PersistenceFact
      (
        PersistenceModel: null,
        new GeneratorDiagnosticInfo(StateGeneratorDiagnostics.NestedPersistentStateId, locationInfo, new EquatableArray<string>([className])),
        stateKey,
        method
      );
    }

    string? failure = null;
    if (!classDeclarationSyntax.Modifiers.Any(modifierSyntaxToken => modifierSyntaxToken.IsKind(SyntaxKind.PartialKeyword)))
      failure = $"'{namedTypeSymbol.ToDisplayString()}' is not partial; add the partial modifier so the generated Load can join it";

    INamedTypeSymbol? stateBaseNamedTypeSymbol = StateSymbolFacts.GetTimeWarpStateType(generatorSyntaxContext.SemanticModel.Compilation);
    if (failure is null && stateBaseNamedTypeSymbol is not null && !StateSymbolFacts.DerivesFromTimeWarpState(namedTypeSymbol, stateBaseNamedTypeSymbol))
      failure = $"'{namedTypeSymbol.ToDisplayString()}' does not derive from State<T>, which provides Sender and CancellationToken";

    if (failure is not null)
    {
      return new PersistenceFact
      (
        PersistenceModel: null,
        new GeneratorDiagnosticInfo
        (
          StateGeneratorDiagnostics.CannotGenerateMemberId,
          locationInfo,
          new EquatableArray<string>([$"{namedTypeSymbol.Name}.Load", namedTypeSymbol.ToDisplayString(), failure])
        ),
        stateKey,
        method
      );
    }

    string? namespaceName = namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString()
      : null;
    string typeParameters = namedTypeSymbol.TypeParameters.Length == 0
      ? string.Empty
      : $"<{string.Join(", ", namedTypeSymbol.TypeParameters.Select(typeParameterSymbol => typeParameterSymbol.Name))}>";
    string hintName = $"{namespaceName ?? "Global"}.{namedTypeSymbol.MetadataName}_Persistence.g.cs";

    return new PersistenceFact(new PersistenceModel(namespaceName, className + typeParameters, hintName), GeneratorDiagnosticInfo: null, stateKey, method);
  }

  private static string? GetMethod(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass is not { Name: "PersistentStateAttribute" }) continue;
      if (attributeData.ConstructorArguments.Length == 0) continue;

      TypedConstant typedConstant = attributeData.ConstructorArguments[0];
      if (typedConstant.Type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } enumTypeNamedTypeSymbol || typedConstant.Value is null) return null;

      return enumTypeNamedTypeSymbol.GetMembers()
        .OfType<IFieldSymbol>()
        .FirstOrDefault(fieldSymbol => fieldSymbol.HasConstantValue && Equals(fieldSymbol.ConstantValue, typedConstant.Value))
        ?.Name;
    }

    return null;
  }
}
