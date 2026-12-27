#region Purpose
// The [Reducer] rule shared as linked source by the State generator (which emits the Handler) and ReducerAnalyzer
// (TWS0014, which reports a [Reducer] the generator will not serve and says why).
#endregion

#region Design
// Task 144, Option 3b. One rule in one file, so the analyzer and the generator cannot drift (task 142). The analyzer
// project compiles it via <Compile Include ... Link>: only Roslyn and BCL types, only the global usings both projects
// share, internal visibility.
// The generator emits <ActionSet>.<HandlerName> : StateActionHandler<Action> that calls the action set's
//   static void Reduce(TState state, Action action)
// The shape, checked in this order (the first failure is the reason):
//   1. Placement: a class named Action, directly in a class whose name ends in ActionSet, directly in a type that
//      implements TimeWarp.State.IState. ActionSetShape uses the same nesting, so a fact exists for every accepted
//      action and the generator needs no second scan.
//   2. Nothing generic, and the state is not abstract (Store.GetState<T> could not create it).
//   3. The Action implements TimeWarp.Mediator.IAction (StateActionHandler<TAction> requires it).
//   4. The action set, the state and every containing type are partial, so the emitted partial merges.
//   5. The Action is public or internal. The Handler takes the same accessibility, so its base type is never less
//      accessible than the Handler (CS0060) and a public Action in a library still gets a public Handler.
//   6. The handler name (the attribute's handlerTypeName argument, default Handler) is a simple identifier. Mediator
//      resolves it relative to the Action's containing type, so a dotted name would point outside the action set.
//   7. The action set has no member of that name already, apart from the one this generator emitted. The analyzer
//      runs on the final compilation and sees the generated Handler, so a type carrying
//      [GeneratedCode("TimeWarp.State.SourceGenerator", ...)] does not count.
//   8. Exactly one static, non-generic, void Reduce(TState, Action) with no ref parameters is declared in the action
//      set. Any accessibility works, because the Handler is nested in the action set.
// Known limit, shared with the catalog fact: the generator's transform reruns only when the Action's own tree changes.
// A Reduce method declared in another partial file shows up on that tree's next edit.

// The handlerTypeName constructor argument, including its default. Null when it is not a string.
#endregion

namespace TimeWarp.State.Facts;

internal sealed class ReducerPlan
{
  public ReducerPlan(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol actionSetNamedTypeSymbol, INamedTypeSymbol actionNamedTypeSymbol, string handlerName, string accessibility)
  {
    NamedTypeSymbol = namedTypeSymbol;
    ActionSetNamedTypeSymbol = actionSetNamedTypeSymbol;
    ActionNamedTypeSymbol = actionNamedTypeSymbol;
    HandlerName = handlerName;
    Accessibility = accessibility;
  }

  public INamedTypeSymbol NamedTypeSymbol { get; }
  public INamedTypeSymbol ActionSetNamedTypeSymbol { get; }
  public INamedTypeSymbol ActionNamedTypeSymbol { get; }
  public string HandlerName { get; }
  public string Accessibility { get; }
}

internal static class ReducerFacts
{
  public const string AttributeMetadataName = "TimeWarp.State.ReducerAttribute";
  public const string ActionInterfaceMetadataName = "TimeWarp.Mediator.IAction";
  public const string GeneratedCodeAttributeMetadataName = "System.CodeDom.Compiler.GeneratedCodeAttribute";
  public const string GeneratorToolName = "TimeWarp.State.SourceGenerator";
  public const string HandlerTypeNameParameter = "handlerTypeName";
  public const string DefaultHandlerName = "Handler";
  public const string ReduceMethodName = "Reduce";

  public static AttributeData? FindAttribute(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol reducerAttributeNamedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, reducerAttributeNamedTypeSymbol))
        return attributeData;
    }

    return null;
  }

  public static ReducerPlan? Analyze(INamedTypeSymbol namedTypeSymbol, AttributeData attributeData, Compilation compilation, out string? failure)
  {
    failure = null;
    if (namedTypeSymbol.Name != "Action" || namedTypeSymbol.TypeKind != TypeKind.Class
        || namedTypeSymbol.ContainingType is not { TypeKind: TypeKind.Class } actionSetNamedTypeSymbol
        || !actionSetNamedTypeSymbol.Name.EndsWith("ActionSet", StringComparison.Ordinal)
        || actionSetNamedTypeSymbol.ContainingType is not { } stateNamedTypeSymbol
        || compilation.GetTypeByMetadataName(StateSymbolFacts.StateInterfaceMetadataName) is not { } stateInterfaceNamedTypeSymbol
        || !StateSymbolFacts.ImplementsState(stateNamedTypeSymbol, stateInterfaceNamedTypeSymbol))
    {
      failure = "it is not the nested Action class of an *ActionSet inside a state";
      return null;
    }

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (currentNamedTypeSymbol.IsGenericType)
      {
        failure = $"'{currentNamedTypeSymbol.ToDisplayString()}' is generic, so Mediator cannot name the generated handler";
        return null;
      }
    }

    if (stateNamedTypeSymbol.IsAbstract)
    {
      failure = $"the state '{stateNamedTypeSymbol.ToDisplayString()}' is abstract, so the store cannot provide it to Reduce";
      return null;
    }

    INamedTypeSymbol? actionInterfaceNamedTypeSymbol = compilation.GetTypeByMetadataName(ActionInterfaceMetadataName);
    if (actionInterfaceNamedTypeSymbol is null || !namedTypeSymbol.AllInterfaces.Contains(actionInterfaceNamedTypeSymbol, SymbolEqualityComparer.Default))
    {
      failure = "the Action does not implement IAction";
      return null;
    }

    for (INamedTypeSymbol? current2NamedTypeSymbol = actionSetNamedTypeSymbol; current2NamedTypeSymbol is not null; current2NamedTypeSymbol = current2NamedTypeSymbol.ContainingType)
    {
      if (!IsPartial(current2NamedTypeSymbol))
      {
        failure = $"'{current2NamedTypeSymbol.ToDisplayString()}' is not partial; add the partial modifier so the generated handler can join it";
        return null;
      }
    }

    string accessibility;
    switch (namedTypeSymbol.DeclaredAccessibility)
    {
      case Microsoft.CodeAnalysis.Accessibility.Public:
        accessibility = "public";
        break;
      case Microsoft.CodeAnalysis.Accessibility.Internal:
      case Microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal:
        accessibility = "internal";
        break;
      default:
        failure = "the Action is private or protected, so the generated handler and Mediator cannot reach it";
        return null;
    }

    string? handlerName = ReadHandlerName(attributeData);
    if (handlerName is null || !SyntaxFacts.IsValidIdentifier(handlerName))
    {
      failure = $"the handler name '{handlerName}' is not a simple type name; the generator emits one type nested in the action set";
      return null;
    }

    INamedTypeSymbol? generatedCodeNamedTypeSymbol = compilation.GetTypeByMetadataName(GeneratedCodeAttributeMetadataName);
    foreach (ISymbol symbol in actionSetNamedTypeSymbol.GetMembers(handlerName))
    {
      if (!IsEmittedByThisGenerator(symbol, generatedCodeNamedTypeSymbol))
      {
        failure = $"the action set already declares '{handlerName}'; remove it, or remove [Reducer] and keep the hand-written handler";
        return null;
      }
    }

    int reducers = actionSetNamedTypeSymbol.GetMembers(ReduceMethodName)
      .OfType<IMethodSymbol>()
      .Count(methodSymbol => IsReducer(methodSymbol, stateNamedTypeSymbol, namedTypeSymbol));
    if (reducers != 1)
    {
      failure = $"the action set does not declare 'static void {ReduceMethodName}({stateNamedTypeSymbol.Name} state, Action action)'";
      return null;
    }

    return new ReducerPlan(stateNamedTypeSymbol, actionSetNamedTypeSymbol, namedTypeSymbol, handlerName, accessibility);
  }

  public static string? ReadHandlerName(AttributeData attributeData)
  {
    if (attributeData.AttributeConstructor is not { } methodSymbol) return DefaultHandlerName;

    int count = Math.Min(methodSymbol.Parameters.Length, attributeData.ConstructorArguments.Length);
    for (int index = 0; index < count; index++)
    {
      if (methodSymbol.Parameters[index].Name != HandlerTypeNameParameter) continue;
      return attributeData.ConstructorArguments[index].Value as string;
    }

    return DefaultHandlerName;
  }

  internal static bool IsReducer(IMethodSymbol methodSymbol, INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol actionNamedTypeSymbol) =>
    methodSymbol.IsStatic
    && methodSymbol.ReturnsVoid
    && !methodSymbol.IsGenericMethod
    && methodSymbol.Parameters.Length == 2
    && methodSymbol.Parameters.All(parameterSymbol => parameterSymbol.RefKind == RefKind.None)
    && SymbolEqualityComparer.Default.Equals(methodSymbol.Parameters[0].Type, namedTypeSymbol)
    && SymbolEqualityComparer.Default.Equals(methodSymbol.Parameters[1].Type, actionNamedTypeSymbol);

  private static bool IsEmittedByThisGenerator(ISymbol symbol, INamedTypeSymbol? namedTypeSymbol) =>
    namedTypeSymbol is not null
    && symbol is INamedTypeSymbol
    && symbol.GetAttributes().Any(attributeData =>
      SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, namedTypeSymbol)
      && attributeData.ConstructorArguments.Length > 0
      && attributeData.ConstructorArguments[0].Value as string == GeneratorToolName);

  private static bool IsPartial(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.DeclaringSyntaxReferences.Length > 0
    && namedTypeSymbol.DeclaringSyntaxReferences.All(syntaxReference =>
      syntaxReference.GetSyntax() is TypeDeclarationSyntax typeDeclarationSyntax
      && typeDeclarationSyntax.Modifiers.Any(modifierSyntaxToken => modifierSyntaxToken.IsKind(SyntaxKind.PartialKeyword)));
}
