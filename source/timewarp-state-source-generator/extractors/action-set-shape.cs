#region Purpose
// Decides whether a nested `Action` type is a State action set the generators should serve, and if so whether the
// generated State.Method can compile. Shared by the ActionSet method generator and the action catalog generator.
#endregion

#region Design
// Discovery is semantic. The Action is a class, record or struct named `Action`, directly nested in a class whose
// name ends in `ActionSet`, which is directly nested in a type that implements TimeWarp.State.IState (State<T> does).
// IState rather than State<T>: a hand-rolled IState that compiled with the generated method before must keep it.
// Anything else is not an action set: Analyze returns null and the generators stay silent. That covers a nested
// *ActionSet in a static docs class, which used to receive a `partial class Docs` that did not compile.
//
// When it is an action set but the generated method could not compile, Failure names the reason. What happens next
// depends on ServedBefore, the shapes the pre-141 generator emitted a method for: a non-record class Action in a
// non-record class state. For those, every Failure below used to surface as a compiler error in generated code, so
// the method generator reports TWSG003 instead. Every other shape (a record or struct Action, or an ActionSet in a
// record or struct state) got no generated code before and compiled; a Failure there is skipped silently, because an
// Error would break a build that passes today (review round 1, M1). The catalog generator skips the entry on any
// Failure, so the user never sees a follow-on CS1061 in the catalog.
//
// MethodDeclaredByUser: the state already has the method, so the generator emits nothing. UserMethodCallable says
// whether that method also takes exactly the generated parameters with a trailing `externalCancellationToken` and
// returns Task, so the catalog executor's call binds. When it does not, the catalog skips the entry (M3): on master a
// record Action was never cataloged, so a hand-written method of another signature compiled.
//
// Generated method accessibility is public, except when the state is effectively public and a parameter type is only
// internal. That used to be CS0051, so internal is the only form that compiles and nothing that compiled changes.

// The shapes the pre-141 generator emitted a method for: its predicate matched a ClassDeclarationSyntax `Action`
// inside a ClassDeclarationSyntax `*ActionSet` whose parent was a ClassDeclarationSyntax. A record is a
// RecordDeclarationSyntax and a struct a StructDeclarationSyntax, so neither the Action nor the state may be one.
// The state already declares the method by hand, so the generator emits nothing and the catalog calls the user's.
// - A shape that was not served before got no generated method, so apps wrote their own (the test app's
// ApplicationState.FiveSecondTask). Any user method with the name counts: adding a generated overload beside it
// could make an existing call ambiguous (CS0121), which would break code that compiles today.
// - A plain class Action in a class state always had a generated method, so only an identical parameter list
// counts (that was CS0111).
// The catalog executor calls `state.Method(arg0, ..., argN, externalCancellationToken: ct)` and returns the result
// as a Task, omitting trailing parameters that have a default. A user method binds only when it is an instance
// method reachable from the assembly, returns Task, names its last parameter externalCancellationToken, and has a
// default wherever the generated method does.
// Only the Action's and ActionSet's own type parameters matter: inside a generic state, `new XActionSet.Action()`
// binds through the state's type parameters already.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed record ActionSetAnalysis
(
  INamedTypeSymbol StateNamedTypeSymbol,
  INamedTypeSymbol ActionSetNamedTypeSymbol,
  INamedTypeSymbol ActionNamedTypeSymbol,
  string MethodName,
  string MethodAccessibility,
  ActionConstruction ActionConstruction,
  string? Failure,
  bool MethodDeclaredByUser,
  bool UserMethodCallable,
  bool ServedBefore
);

internal static class ActionSetShape
{
  public const string StateInterfaceMetadataName = "TimeWarp.State.IState";
  public const string ExternalCancellationTokenName = "externalCancellationToken";

  public static bool IsCandidateSyntax(SyntaxNode syntaxNode) =>
    syntaxNode is TypeDeclarationSyntax { Identifier.ValueText: "Action", Parent: ClassDeclarationSyntax classDeclarationSyntax }
    && syntaxNode is not InterfaceDeclarationSyntax
    && classDeclarationSyntax.Identifier.ValueText.EndsWith("ActionSet", StringComparison.Ordinal)
    && classDeclarationSyntax.Parent is TypeDeclarationSyntax;

  public static ActionSetAnalysis? Analyze(INamedTypeSymbol namedTypeSymbol, Compilation compilation, CancellationToken cancellationToken)
  {
    if (namedTypeSymbol.Name != "Action" || namedTypeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct)) return null;
    if (namedTypeSymbol.ContainingType is not { TypeKind: TypeKind.Class } actionSetNamedTypeSymbol) return null;
    if (!actionSetNamedTypeSymbol.Name.EndsWith("ActionSet", StringComparison.Ordinal)) return null;
    if (actionSetNamedTypeSymbol.ContainingType is not { } stateNamedTypeSymbol) return null;

    INamedTypeSymbol? stateInterfaceNamedTypeSymbol = compilation.GetTypeByMetadataName(StateInterfaceMetadataName);
    if (stateInterfaceNamedTypeSymbol is null || !stateNamedTypeSymbol.AllInterfaces.Contains(stateInterfaceNamedTypeSymbol, SymbolEqualityComparer.Default)) return null;

    string methodName = actionSetNamedTypeSymbol.Name.Replace(oldValue: "ActionSet", newValue: "");
    bool servedBefore = WasServedBefore(namedTypeSymbol, stateNamedTypeSymbol);
    ActionConstruction actionConstruction = methodName.Length == 0 || IsGeneric(namedTypeSymbol, actionSetNamedTypeSymbol)
      ? new ActionConstruction(null, [], [])
      : ActionSetConstructorParser.Parse(namedTypeSymbol, cancellationToken);

    List<IMethodSymbol> sameSignature = methodName.Length == 0 ? [] : FindSameSignature(stateNamedTypeSymbol, methodName, actionConstruction, compilation);
    bool declaredByUser = methodName.Length > 0
      && (sameSignature.Count > 0 || (!servedBefore && stateNamedTypeSymbol.GetMembers(methodName).OfType<IMethodSymbol>().Any()));
    bool userMethodCallable = declaredByUser && sameSignature.Any(methodSymbol => IsCallableByCatalog(methodSymbol, actionConstruction, compilation));
    string accessibility = "public";
    string? failure = declaredByUser ? null : FindFailure(stateNamedTypeSymbol, actionSetNamedTypeSymbol, namedTypeSymbol, methodName, actionConstruction, ref accessibility);
    return new ActionSetAnalysis
    (
      stateNamedTypeSymbol, actionSetNamedTypeSymbol, namedTypeSymbol, methodName, accessibility, actionConstruction, failure, declaredByUser, userMethodCallable, servedBefore
    );
  }

  internal static bool WasServedBefore(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol stateNamedTypeSymbol) =>
    namedTypeSymbol is { TypeKind: TypeKind.Class, IsRecord: false } && stateNamedTypeSymbol is { TypeKind: TypeKind.Class, IsRecord: false };

  private static List<IMethodSymbol> FindSameSignature(INamedTypeSymbol namedTypeSymbol, string methodName, ActionConstruction actionConstruction, Compilation compilation)
  {
    INamedTypeSymbol? nullableNamedTypeSymbol = compilation.GetSpecialType(SpecialType.System_Nullable_T) as INamedTypeSymbol;
    INamedTypeSymbol? tokenNamedTypeSymbol = compilation.GetTypeByMetadataName("System.Threading.CancellationToken");
    if (nullableNamedTypeSymbol is null || tokenNamedTypeSymbol is null) return [];

    List<ITypeSymbol> generated = [.. actionConstruction.ParameterTypes, nullableNamedTypeSymbol.Construct(tokenNamedTypeSymbol)];
    return namedTypeSymbol.GetMembers(methodName)
      .OfType<IMethodSymbol>()
      .Where(methodSymbol => methodSymbol.Parameters.Length == generated.Count
        && methodSymbol.Parameters.Select(parameterSymbol => parameterSymbol.Type).SequenceEqual(generated, SymbolEqualityComparer.Default))
      .ToList();
  }

  private static bool IsCallableByCatalog(IMethodSymbol methodSymbol, ActionConstruction actionConstruction, Compilation compilation)
  {
    if (methodSymbol.IsStatic || !IsAccessibleFromState(methodSymbol.DeclaredAccessibility))
      return false;

    INamedTypeSymbol? namedTypeSymbol = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
    if (namedTypeSymbol is null || !SymbolEqualityComparer.Default.Equals(methodSymbol.ReturnType, namedTypeSymbol)) return false;

    if (methodSymbol.Parameters[methodSymbol.Parameters.Length - 1].Name != ExternalCancellationTokenName) return false;

    for (int index = 0; index < actionConstruction.Parameters.Count; index++)
    {
      if (actionConstruction.Parameters[index].DefaultValue is not null && !methodSymbol.Parameters[index].HasExplicitDefaultValue)
        return false;
    }

    return true;
  }

  private static string? FindFailure
  (
    INamedTypeSymbol namedTypeSymbol,
    INamedTypeSymbol actionSetNamedTypeSymbol,
    INamedTypeSymbol actionNamedTypeSymbol,
    string methodName,
    ActionConstruction actionConstruction,
    ref string accessibility
  )
  {
    if (methodName.Length == 0)
      return $"the action set '{actionSetNamedTypeSymbol.Name}' has no name before 'ActionSet' to name the method";

    if (IsGeneric(actionNamedTypeSymbol, actionSetNamedTypeSymbol))
      return "the Action or its ActionSet is generic, so the method cannot name the Action";

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (!IsPartial(currentNamedTypeSymbol))
        return $"'{currentNamedTypeSymbol.ToDisplayString()}' is not partial; add the partial modifier so the generated method can join it";
    }

    if (actionNamedTypeSymbol.IsAbstract)
      return "the Action is abstract and cannot be constructed";

    if (!IsAccessibleFromState(actionNamedTypeSymbol.DeclaredAccessibility))
      return "the Action is private or protected inside its ActionSet, so the state cannot construct it";

    if (actionConstruction.ConstructorMethodSymbol is { } methodSymbol && !IsAccessibleFromState(methodSymbol.DeclaredAccessibility))
      return "the Action constructor is private or protected, so the state cannot call it";

    HashSet<string> names = new(StringComparer.Ordinal);
    foreach (ActionParameterModel actionParameterModel in actionConstruction.Parameters)
    {
      if (actionParameterModel.CatalogName == ExternalCancellationTokenName)
        return $"parameter '{actionParameterModel.CatalogName}' collides with the generated '{ExternalCancellationTokenName}' parameter";
      if (!names.Add(actionParameterModel.CatalogName))
        return $"two parameters would both be named '{actionParameterModel.CatalogName}' (a required member and a constructor parameter)";
    }

    ISymbol? symbol = namedTypeSymbol.GetMembers(methodName).FirstOrDefault(memberSymbol => memberSymbol.Kind != SymbolKind.Method);
    if (symbol is not null)
      return $"'{namedTypeSymbol.ToDisplayString()}' already has a {symbol.Kind.ToString().ToLowerInvariant()} named '{methodName}'";

    int stateRank = EffectiveRank(namedTypeSymbol);
    int parameterRank = actionConstruction.ConstructorMethodSymbol?.Parameters.Select(parameterSymbol => EffectiveRank(parameterSymbol.Type)).DefaultIfEmpty(PublicRank).Min() ?? PublicRank;
    parameterRank = Math.Min(parameterRank, RequiredMemberRank(actionNamedTypeSymbol));
    if (parameterRank < InternalRank)
      return "a parameter type is private or protected, so a method on the state cannot expose it";
    if (stateRank == PublicRank && parameterRank == InternalRank)
      accessibility = "internal";

    return null;
  }

  private const int PublicRank = 2;
  private const int InternalRank = 1;

  private static int RequiredMemberRank(INamedTypeSymbol namedTypeSymbol)
  {
    int rank = PublicRank;
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (ISymbol symbol in currentNamedTypeSymbol.GetMembers())
      {
        ITypeSymbol? typeSymbol = symbol switch
        {
          IPropertySymbol { IsRequired: true } propertySymbol => propertySymbol.Type,
          IFieldSymbol { IsRequired: true } fieldSymbol => fieldSymbol.Type,
          _ => null
        };
        if (typeSymbol is not null) rank = Math.Min(rank, EffectiveRank(typeSymbol));
      }
    }

    return rank;
  }

  private static bool IsGeneric(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol actionSetNamedTypeSymbol) =>
    namedTypeSymbol.TypeParameters.Length > 0 || actionSetNamedTypeSymbol.TypeParameters.Length > 0;

  private static bool IsAccessibleFromState(Accessibility accessibility) =>
    accessibility is not (Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal);

  internal static bool IsPartial(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.DeclaringSyntaxReferences.Length > 0
    && namedTypeSymbol.DeclaringSyntaxReferences.All(syntaxReference =>
      syntaxReference.GetSyntax() is TypeDeclarationSyntax typeDeclarationSyntax
      && typeDeclarationSyntax.Modifiers.Any(modifierSyntaxToken => modifierSyntaxToken.IsKind(SyntaxKind.PartialKeyword)));

  private static int Rank(Accessibility accessibility) => accessibility switch
  {
    Accessibility.Public or Accessibility.NotApplicable => PublicRank,
    Accessibility.Internal or Accessibility.ProtectedOrInternal => InternalRank,
    _ => 0
  };

  internal static int EffectiveRank(ITypeSymbol typeSymbol)
  {
    switch (typeSymbol)
    {
      case IArrayTypeSymbol arrayTypeSymbol:
        return EffectiveRank(arrayTypeSymbol.ElementType);
      case IPointerTypeSymbol pointerTypeSymbol:
        return EffectiveRank(pointerTypeSymbol.PointedAtType);
      case INamedTypeSymbol namedTypeSymbol:
        int rank = PublicRank;
        for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
          rank = Math.Min(rank, Rank(currentNamedTypeSymbol.DeclaredAccessibility));
        foreach (ITypeSymbol argumentTypeSymbol in namedTypeSymbol.TypeArguments)
          rank = Math.Min(rank, EffectiveRank(argumentTypeSymbol));
        return rank;
      default:
        return PublicRank;
    }
  }
}
