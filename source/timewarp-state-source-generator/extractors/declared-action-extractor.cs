#region Purpose
// Turns the GeneratedRequestPattern declarations on one source type into ActionFacts for the actions another
// generator emits under a State type: the dispatch method, the catalog entry, and the manifest row (origin
// "declared"). Task 160, the State half of Mediator task 043.
#endregion

#region Design
// Candidates (IsCandidateSyntax): any type declaration with an attribute list. The pattern attribute may be derived
// (architecture's [ContractState]) and live in a reference, so the name cannot be matched syntactically; Mediator's
// own extractor uses the same predicate. Only the first declaration of a partial host produces facts.
// DeclaredActionFacts (linked into the analyzer too) reads and places the declarations. A declared request that
// already resolves in this compilation was written in source, so ActionFactExtractor serves it and this skips it.
// What a declared action gets, compared with a source action:
// - Dispatch method: State cannot see the Action, so it does not know its constructor. The method takes the Action
//   and sends it: `internal Task Create(CreateActionSet.Action action, CancellationToken? externalCancellationToken)`.
//   Internal because the Action's accessibility is unknown and public could be CS0051; the emitting generator can
//   add a public, typed overload beside it. Skipped when the state already has a member with that name (the user's
//   or another generator's method wins, as ActionSetShape's MethodDeclaredByUser) or when the state chain is not
//   partial (the sibling generator could not nest the Action either, so the compiler already reports it).
// - Catalog entry: always, unless the method is skipped. Name is the default <State>.<ActionSet> rule. Description
//   comes from the contract's System.ComponentModel.DescriptionAttribute or, failing that, the first attribute on the
//   contract with a string named argument Description; Permissions from the first attribute on the contract with a
//   string[] named argument Permissions. Otherwise both are empty. No new State attribute (task 160 scope): the
//   declaring generator owns the contract and its attributes. The one parameter is the Action, so a host passes an
//   Action instance (ActionCatalogArguments.Get returns an argument that already has the type).
// - Manifest row: Type is the runtime name, Method the dispatch method when it exists, the Action parameter, the
//   catalog name, Tracked false (the Action's attributes are invisible), Origin "declared", and the declaration's
//   handler and response.
// - No [Reducer] handler: the emitting generator owns the handler. No diagnostic: Mediator's TWM013 reports a bad
//   pattern, and DeclaredActionAnalyzer (TWS0015) reports a declared action the final compilation lacks.
// Known limit, shared with ActionFactExtractor: the transform reruns when the host's tree changes, so a state that
// becomes partial in another file shows up on the host's next edit.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class DeclaredActionExtractor
{
  private const string ActionParameterName = "action";
  private const string DescriptionAttributeMetadataName = "System.ComponentModel.DescriptionAttribute";

  public static bool IsCandidateSyntax(SyntaxNode syntaxNode) =>
    syntaxNode is TypeDeclarationSyntax { AttributeLists.Count: > 0 } and not InterfaceDeclarationSyntax;

  public static EquatableArray<ActionFact>? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(generatorSyntaxContext.Node, cancellationToken) is not INamedTypeSymbol namedTypeSymbol) return null;
    if (namedTypeSymbol.DeclaringSyntaxReferences.FirstOrDefault() is not { } syntaxReference
        || syntaxReference.SyntaxTree != generatorSyntaxContext.Node.SyntaxTree
        || syntaxReference.Span != generatorSyntaxContext.Node.Span)
      return null;

    Compilation compilation = generatorSyntaxContext.SemanticModel.Compilation;
    if (DeclaredActionFacts.GetPatternAttribute(compilation) is not { } patternAttributeNamedTypeSymbol) return null;

    List<ActionFact> facts = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (DeclaredAction declaredAction in DeclaredActionFacts.Read(namedTypeSymbol, compilation, patternAttributeNamedTypeSymbol, cancellationToken))
    {
      if (!seen.Add(declaredAction.RequestName)) continue;
      if (DeclaredActionFacts.ResolveDotted(compilation, declaredAction.RequestName) is not null) continue;

      facts.Add(CreateFact(declaredAction, compilation));
    }

    return facts.Count == 0 ? null : new EquatableArray<ActionFact>(facts);
  }

  private static ActionFact CreateFact(DeclaredAction declaredAction, Compilation compilation)
  {
    string actionType = "global::" + declaredAction.RequestName;
    ActionParameterModel actionParameterModel = new
    (
      Type: actionType,
      Name: ActionParameterName,
      DefaultValue: null,
      TypeOfName: actionType,
      JsonSchema: null,
      CatalogName: ActionParameterName,
      DefaultExpression: null,
      InitializerMember: null
    );

    bool memberExists = declaredAction.StateNamedTypeSymbol.GetMembers(declaredAction.MethodName).Any();
    bool userMethod = declaredAction.StateNamedTypeSymbol.GetMembers(declaredAction.MethodName).OfType<IMethodSymbol>().Any();
    ActionSetMethodModel? actionSetMethodModel = memberExists || !IsPartialChain(declaredAction.StateNamedTypeSymbol)
      ? null
      : CreateMethodModel(declaredAction, actionParameterModel);
    CatalogEntryModel? catalogEntryModel = actionSetMethodModel is null ? null : CreateCatalogEntry(declaredAction, actionParameterModel, compilation);

    return new ActionFact
    (
      StateSymbolFacts.FullMetadataName(declaredAction.StateNamedTypeSymbol),
      actionSetMethodModel,
      GeneratorDiagnosticInfo: null,
      catalogEntryModel,
      new ManifestActionModel
      (
        Type: DeclaredActionFacts.RuntimeName(compilation, declaredAction.RequestName),
        Name: declaredAction.ActionSetName + ".Action",
        Method: actionSetMethodModel is not null || userMethod ? declaredAction.MethodName : null,
        ParametersEquatableArray: new EquatableArray<ManifestParameterModel>([new ManifestParameterModel(ActionParameterName, declaredAction.RequestName, null, Required: true)]),
        Catalog: catalogEntryModel?.Name,
        Tracked: false,
        Origin: ManifestActionModel.DeclaredOrigin,
        Handler: DeclaredActionFacts.RuntimeName(compilation, declaredAction.HandlerName),
        Response: DeclaredActionFacts.ResponseName(compilation, declaredAction.RequestInterfaceName)
      ),
      ReducerHandlerModel: null
    );
  }

  private static bool IsPartialChain(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (!ActionSetShape.IsPartial(currentNamedTypeSymbol)) return false;
    }

    return true;
  }

  private static ActionSetMethodModel CreateMethodModel(DeclaredAction declaredAction, ActionParameterModel actionParameterModel)
  {
    List<string> typeHeaders = [];
    List<string> hintPath = [];
    for (INamedTypeSymbol? namedTypeSymbol = declaredAction.StateNamedTypeSymbol; namedTypeSymbol is not null; namedTypeSymbol = namedTypeSymbol.ContainingType)
    {
      typeHeaders.Insert(0, $"partial {ActionFactExtractor.Keyword(namedTypeSymbol)} {ActionFactExtractor.Declaration(namedTypeSymbol)}");
      hintPath.Insert(0, namedTypeSymbol.MetadataName);
    }

    string? namespaceName = declaredAction.StateNamedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString()
      : null;

    return new ActionSetMethodModel
    (
      namespaceName,
      new EquatableArray<string>(typeHeaders),
      declaredAction.ActionSetName,
      declaredAction.MethodName,
      Accessibility: "internal",
      new EquatableArray<ActionParameterModel>([actionParameterModel]),
      HintName: $"{namespaceName ?? "Global"}.{string.Join("+", hintPath)}.{declaredAction.ActionSetName}_Method.g.cs",
      SendsActionParameter: true
    );
  }

  private static CatalogEntryModel CreateCatalogEntry(DeclaredAction declaredAction, ActionParameterModel actionParameterModel, Compilation compilation)
  {
    ImmutableArray<AttributeData> attributes = declaredAction.ContractNamedTypeSymbol.GetAttributes();
    INamedTypeSymbol? namedTypeSymbol = compilation.GetTypeByMetadataName(DescriptionAttributeMetadataName);

    string? description = attributes
      .Where(attributeData => namedTypeSymbol is not null && SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, namedTypeSymbol))
      .Select(attributeData => attributeData.ConstructorArguments.FirstOrDefault().Value as string)
      .FirstOrDefault(value => value is not null);
    description ??= attributes
      .SelectMany(attributeData => attributeData.NamedArguments)
      .Where(argumentKeyValuePair => argumentKeyValuePair.Key == "Description" && argumentKeyValuePair.Value.Value is string)
      .Select(argumentKeyValuePair => (string)argumentKeyValuePair.Value.Value!)
      .FirstOrDefault();

    List<string> permissions = attributes
      .SelectMany(attributeData => attributeData.NamedArguments)
      .Where(argumentKeyValuePair => argumentKeyValuePair.Key == "Permissions" && argumentKeyValuePair.Value.Kind == TypedConstantKind.Array && !argumentKeyValuePair.Value.IsNull)
      .Select(argumentKeyValuePair => argumentKeyValuePair.Value.Values.Select(typedConstant => typedConstant.Value as string ?? string.Empty).ToList())
      .FirstOrDefault() ?? [];

    return new CatalogEntryModel
    (
      Name: CatalogActionFacts.GetDefaultName(declaredAction.StateNamedTypeSymbol.Name, declaredAction.ActionSetName),
      Description: description ?? string.Empty,
      DisplayName: null,
      PermissionsEquatableArray: new EquatableArray<string>(permissions),
      Visibility: 1,
      StateType: declaredAction.StateNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ActionType: actionParameterModel.Type,
      MethodName: declaredAction.MethodName,
      ParametersEquatableArray: new EquatableArray<ActionParameterModel>([actionParameterModel])
    );
  }
}
