#region Purpose
// Turns one `[PersistentState]` class declaration into an equatable PersistenceFact: the Load model, or TWSG001 or
// TWSG003, plus the persistence method the manifest reports.
#endregion

#region Design
// ForAttributeWithMetadataName supplies the bound attribute, including aliases.
// Load needs the Plus request and an available Load(CancellationToken?) signature. Dispatch methods
// are invisible in this compilation, so check matching action sets using the dispatch analysis too.
// Nested [PersistentState] is unsupported. Policies nest actions in states, not states in types, so the extractor
// reports TWSG001 and emits nothing, instead of building a containing-type partial chain.
// The rest is semantic. Namespace and type parameters come from the symbol, so a global-namespace or generic state
// gets a partial that merges. Success facts carry no location. Failures carry an equatable LocationInfo.
// Analyzer contract:
// | Assumption                                                     | Guard                                           |
// |----------------------------------------------------------------|-------------------------------------------------|
// | the [PersistentState] type is top level                        | generator: TWSG001                              |
// | the type is partial                                            | generator: TWSG003 (was CS0260)                 |
// | the type derives from State<T> (Sender, CancellationToken)     | generator: TWSG003 when State<T> is referenced  |
// | Load(CancellationToken?) has no member or action set conflict  | generator: TWSG003                              |
// | TimeWarp.State.Plus provides LoadPersistentStateRequest         | generator: TWSG003                              |
// | AttributeUsage(Class) keeps it off structs and records structs | the compiler (CS0592)                           |

// The PersistentStateMethod member name (SessionStorage, LocalStorage) from the bound attribute's first argument.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class PersistenceFactExtractor
{
  public const string AttributeMetadataName = "TimeWarp.Features.Persistence.PersistentStateAttribute";
  private const string RequestMetadataName = "TimeWarp.State.Plus.PersistentState.LoadPersistentStateRequest";

  public static PersistenceFact Extract(GeneratorAttributeSyntaxContext generatorAttributeSyntaxContext, CancellationToken cancellationToken)
  {
    ClassDeclarationSyntax classDeclarationSyntax = (ClassDeclarationSyntax)generatorAttributeSyntaxContext.TargetNode;
    INamedTypeSymbol namedTypeSymbol = (INamedTypeSymbol)generatorAttributeSyntaxContext.TargetSymbol;
    Compilation compilation = generatorAttributeSyntaxContext.SemanticModel.Compilation;
    string stateKey = StateSymbolFacts.FullMetadataName(namedTypeSymbol);
    string? method = GetMethod(generatorAttributeSyntaxContext.Attributes[0]);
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

    INamedTypeSymbol? stateBaseNamedTypeSymbol = StateSymbolFacts.GetTimeWarpStateType(compilation);
    if (failure is null && stateBaseNamedTypeSymbol is not null && !StateSymbolFacts.DerivesFromTimeWarpState(namedTypeSymbol, stateBaseNamedTypeSymbol))
      failure = $"'{namedTypeSymbol.ToDisplayString()}' does not derive from State<T>, which provides Sender and CancellationToken";

    if (failure is null && HasLoadConflict(namedTypeSymbol, compilation, cancellationToken))
      failure = $"'{namedTypeSymbol.ToDisplayString()}' already has a member or action set that conflicts with Load(CancellationToken?)";
    if (failure is null && compilation.GetTypeByMetadataName(RequestMetadataName) is null)
      failure = $"'{RequestMetadataName}' is unavailable; reference TimeWarp.State.Plus";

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

  private static bool HasLoadConflict(INamedTypeSymbol namedTypeSymbol, Compilation compilation, CancellationToken cancellationToken)
  {
    if (namedTypeSymbol.Name == "Load" || namedTypeSymbol.GetMembers("Load").Any(symbol => symbol is not IMethodSymbol)
        || ActionSetShape.FindSameSignature(namedTypeSymbol, "Load", [], compilation).Count > 0)
      return true;

    foreach (INamedTypeSymbol actionSetNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      if (StateSymbolFacts.RemoveActionSetSuffix(actionSetNamedTypeSymbol.Name) != "Load") continue;
      foreach (INamedTypeSymbol actionNamedTypeSymbol in actionSetNamedTypeSymbol.GetTypeMembers("Action"))
      {
        if (ActionSetShape.Analyze(actionNamedTypeSymbol, compilation, cancellationToken)
            is { Failure: null, MethodDeclaredByUser: false, ActionConstruction.Parameters.Count: 0 })
          return true;
      }
    }

    return false;
  }

  private static string? GetMethod(AttributeData attributeData)
  {
    if (attributeData.ConstructorArguments.Length == 0) return null;

    TypedConstant typedConstant = attributeData.ConstructorArguments[0];
    if (typedConstant.Type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } enumTypeNamedTypeSymbol || typedConstant.Value is null) return null;

    return enumTypeNamedTypeSymbol.GetMembers()
      .OfType<IFieldSymbol>()
      .FirstOrDefault(fieldSymbol => fieldSymbol.HasConstantValue && Equals(fieldSymbol.ConstantValue, typedConstant.Value))
      ?.Name;
  }
}
