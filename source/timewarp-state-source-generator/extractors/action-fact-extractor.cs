#region Purpose
// Turns one nested `*ActionSet.Action` declaration into an equatable ActionFact: the dispatch method model or its
// TWSG003 failure, the [CatalogAction] entry, the manifest entry, and the [Reducer] handler. ActionSetShape is analyzed
// once per action.
#endregion

#region Design
// Before task 142 the ActionSet method generator and the catalog generator each discovered actions and each called
// ActionSetShape.Analyze. Now one transform does it once and fills every part of the fact.
// Candidates (IsCandidateSyntax): a non-interface type named Action directly inside a type whose name ends in
// ActionSet, directly inside a type. That is the union of the two old discoveries. The method generator required the
// ActionSet to be a class declaration (ActionSetShape.IsCandidateSyntax), and the catalog generator went by the
// attribute on any type declaration. Only the first declaration of a partial Action produces a fact, so a partial
// Action yields one method, one entry and one manifest row.
// Parity rules, kept exactly:
// - Method: only when the node also matches ActionSetShape.IsCandidateSyntax. A user-declared method suppresses it.
//   A failure becomes TWSG003 only for shapes served before (ActionSetShape.WasServedBefore). Otherwise it is
//   skipped silently (task 141, review M1).
// - Catalog: only with [CatalogAction] (CatalogActionFacts.FindAttribute), the shared placement rule, an analysis
//   without failure, and a user-declared method only when the executor's call binds (UserMethodCallable).
// - Reducer handler: only with [Reducer] and a plan from ReducerFacts, the rule ReducerAnalyzer (TWS0014) shares. A
//   [Reducer] the rule rejects emits nothing here; the analyzer reports the reason.
// The manifest row exists for every action set whose parent implements IState. Method is the method name when the
// method exists, generated or hand-written. Parameters are the generated method's parameters. Catalog is the catalog
// name when there is an entry. Tracked means [TrackAction] is on the Action.
// Known limit, shared with the old generators: the transform reruns only when the Action's own tree changes, so
// [CatalogAction] added in another partial declaration's file shows up on that tree's next edit.

// A partial Action has several declarations; only the first one produces the fact.
// A shape the pre-141 generator ignored compiled before; an Error would break that build (task 141 review M1).
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class ActionFactExtractor
{
  public const string TrackActionAttributeMetadataName = "TimeWarp.Features.ActionTracking.TrackActionAttribute";

  public static bool IsCandidateSyntax(SyntaxNode syntaxNode) =>
    syntaxNode is TypeDeclarationSyntax { Identifier.ValueText: "Action", Parent: TypeDeclarationSyntax typeDeclarationSyntax }
    && syntaxNode is not InterfaceDeclarationSyntax
    && typeDeclarationSyntax.Identifier.ValueText.EndsWith("ActionSet", StringComparison.Ordinal)
    && typeDeclarationSyntax.Parent is TypeDeclarationSyntax;

  public static ActionFact? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(generatorSyntaxContext.Node, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return null;

    if (namedTypeSymbol.DeclaringSyntaxReferences.FirstOrDefault() is not { } syntaxReference
        || syntaxReference.SyntaxTree != generatorSyntaxContext.Node.SyntaxTree
        || syntaxReference.Span != generatorSyntaxContext.Node.Span)
      return null;

    Compilation compilation = generatorSyntaxContext.SemanticModel.Compilation;
    ActionSetAnalysis? actionSetAnalysis = ActionSetShape.Analyze(namedTypeSymbol, compilation, cancellationToken);
    if (actionSetAnalysis is null) return null;

    (ActionSetMethodModel? actionSetMethodModel, GeneratorDiagnosticInfo? generatorDiagnosticInfo) = ActionSetShape.IsCandidateSyntax(generatorSyntaxContext.Node)
      ? GetMethod(actionSetAnalysis, (TypeDeclarationSyntax)generatorSyntaxContext.Node)
      : (null, null);
    CatalogEntryModel? catalogEntryModel = GetCatalogEntry(namedTypeSymbol, actionSetAnalysis, compilation);

    return new ActionFact
    (
      StateSymbolFacts.FullMetadataName(actionSetAnalysis.StateNamedTypeSymbol),
      actionSetMethodModel,
      generatorDiagnosticInfo,
      catalogEntryModel,
      GetManifest(actionSetAnalysis, catalogEntryModel, compilation),
      GetReducerHandler(namedTypeSymbol, compilation)
    );
  }

  private static (ActionSetMethodModel? Method, GeneratorDiagnosticInfo? Diagnostic) GetMethod
  (
    ActionSetAnalysis actionSetAnalysis,
    TypeDeclarationSyntax typeDeclarationSyntax
  )
  {
    if (actionSetAnalysis.MethodDeclaredByUser) return (null, null);

    if (actionSetAnalysis.Failure is null) return (CreateMethodModel(actionSetAnalysis), null);

    if (!actionSetAnalysis.ServedBefore) return (null, null);

    return
    (
      null,
      new GeneratorDiagnosticInfo
      (
        StateGeneratorDiagnostics.CannotGenerateMemberId,
        LocationInfo.From(typeDeclarationSyntax.Identifier.GetLocation()),
        new EquatableArray<string>([$"{actionSetAnalysis.StateNamedTypeSymbol.Name}.{actionSetAnalysis.MethodName}", actionSetAnalysis.ActionNamedTypeSymbol.ToDisplayString(), actionSetAnalysis.Failure])
      )
    );
  }

  private static ReducerHandlerModel? GetReducerHandler(INamedTypeSymbol namedTypeSymbol, Compilation compilation)
  {
    if (compilation.GetTypeByMetadataName(ReducerFacts.AttributeMetadataName) is not { } reducerAttributeNamedTypeSymbol) return null;
    if (ReducerFacts.FindAttribute(namedTypeSymbol, reducerAttributeNamedTypeSymbol) is not { } attributeData) return null;
    if (ReducerFacts.Analyze(namedTypeSymbol, attributeData, compilation, out _) is not { } reducerPlan) return null;

    List<string> typeHeaders = [];
    List<string> hintPath = [];
    for (INamedTypeSymbol? currentNamedTypeSymbol = reducerPlan.ActionSetNamedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      typeHeaders.Insert(0, $"{(currentNamedTypeSymbol.IsStatic ? "static " : "")}partial {Keyword(currentNamedTypeSymbol)} {Declaration(currentNamedTypeSymbol)}");
      hintPath.Insert(0, currentNamedTypeSymbol.MetadataName);
    }

    string? namespaceName = reducerPlan.NamedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString()
      : null;

    return new ReducerHandlerModel
    (
      namespaceName,
      new EquatableArray<string>(typeHeaders),
      reducerPlan.HandlerName,
      reducerPlan.Accessibility,
      StateType: reducerPlan.NamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ActionSetType: reducerPlan.ActionSetNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ActionType: reducerPlan.ActionNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      HintName: $"{namespaceName ?? "Global"}.{string.Join("+", hintPath)}.{reducerPlan.HandlerName}_Reducer.g.cs"
    );
  }

  private static ActionSetMethodModel CreateMethodModel(ActionSetAnalysis actionSetAnalysis)
  {
    List<string> typeHeaders = [];
    List<string> hintPath = [];
    for (INamedTypeSymbol? namedTypeSymbol = actionSetAnalysis.StateNamedTypeSymbol; namedTypeSymbol is not null; namedTypeSymbol = namedTypeSymbol.ContainingType)
    {
      typeHeaders.Insert(0, $"partial {Keyword(namedTypeSymbol)} {Declaration(namedTypeSymbol)}");
      hintPath.Insert(0, namedTypeSymbol.MetadataName);
    }

    string? namespaceName = actionSetAnalysis.StateNamedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString()
      : null;

    string hintName = $"{namespaceName ?? "Global"}.{string.Join("+", hintPath)}.{actionSetAnalysis.ActionSetNamedTypeSymbol.Name}_Method.g.cs";

    return new ActionSetMethodModel
    (
      namespaceName,
      new EquatableArray<string>(typeHeaders),
      actionSetAnalysis.ActionSetNamedTypeSymbol.Name,
      actionSetAnalysis.MethodName,
      actionSetAnalysis.MethodAccessibility,
      new EquatableArray<ActionParameterModel>(actionSetAnalysis.ActionConstruction.Parameters),
      hintName
    );
  }

  private static CatalogEntryModel? GetCatalogEntry(INamedTypeSymbol namedTypeSymbol, ActionSetAnalysis actionSetAnalysis, Compilation compilation)
  {
    if (compilation.GetTypeByMetadataName(CatalogActionFacts.AttributeMetadataName) is not { } catalogActionNamedTypeSymbol) return null;
    if (CatalogActionFacts.FindAttribute(namedTypeSymbol, catalogActionNamedTypeSymbol) is not { } attributeData) return null;
    if (!CatalogActionFacts.TryGetPlacement(namedTypeSymbol, out INamedTypeSymbol actionSetNamedTypeSymbol, out INamedTypeSymbol stateNamedTypeSymbol)) return null;
    if (actionSetAnalysis.Failure is not null) return null;
    if (actionSetAnalysis.MethodDeclaredByUser && !actionSetAnalysis.UserMethodCallable) return null;

    CatalogActionAttributeFacts catalogActionAttributeFacts = CatalogActionFacts.ReadAttribute(attributeData);
    return new CatalogEntryModel
    (
      Name: CatalogActionFacts.GetName(catalogActionAttributeFacts, stateNamedTypeSymbol, actionSetNamedTypeSymbol),
      Description: catalogActionAttributeFacts.Description,
      DisplayName: catalogActionAttributeFacts.DisplayName,
      PermissionsEquatableArray: new EquatableArray<string>(catalogActionAttributeFacts.Permissions),
      Visibility: catalogActionAttributeFacts.Visibility,
      StateType: stateNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ActionType: namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      MethodName: actionSetAnalysis.MethodName,
      ParametersEquatableArray: new EquatableArray<ActionParameterModel>(actionSetAnalysis.ActionConstruction.Parameters)
    );
  }

  private static ManifestActionModel GetManifest(ActionSetAnalysis actionSetAnalysis, CatalogEntryModel? catalogEntryModel, Compilation compilation)
  {
    bool hasMethod = actionSetAnalysis.MethodName.Length > 0 && (actionSetAnalysis.MethodDeclaredByUser || actionSetAnalysis.Failure is null);
    INamedTypeSymbol? namedTypeSymbol = compilation.GetTypeByMetadataName(TrackActionAttributeMetadataName);
    bool tracked = namedTypeSymbol is not null
      && actionSetAnalysis.ActionNamedTypeSymbol.GetAttributes().Any(attributeData => SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, namedTypeSymbol));

    return new ManifestActionModel
    (
      Type: StateSymbolFacts.FullMetadataName(actionSetAnalysis.ActionNamedTypeSymbol),
      Name: StateSymbolFacts.NestedName(actionSetAnalysis.ActionNamedTypeSymbol, actionSetAnalysis.StateNamedTypeSymbol),
      Method: hasMethod ? actionSetAnalysis.MethodName : null,
      ParametersEquatableArray: new EquatableArray<ManifestParameterModel>
      (
        actionSetAnalysis.ActionConstruction.Parameters.Select(actionParameterModel => new ManifestParameterModel
        (
          actionParameterModel.CatalogName,
          actionParameterModel.TypeOfName.Replace("global::", ""),
          actionParameterModel.DefaultValue,
          Required: actionParameterModel.DefaultValue is null
        ))
      ),
      Catalog: catalogEntryModel?.Name,
      Tracked: tracked
    );
  }

  internal static string Keyword(INamedTypeSymbol namedTypeSymbol) => namedTypeSymbol switch
  {
    { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
    { IsRecord: true } => "record",
    { TypeKind: TypeKind.Struct } => "struct",
    { TypeKind: TypeKind.Interface } => "interface",
    _ => "class"
  };

  internal static string Declaration(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.TypeParameters.Length == 0
      ? ActionSetConstructorParser.Escape(namedTypeSymbol.Name)
      : $"{ActionSetConstructorParser.Escape(namedTypeSymbol.Name)}<{string.Join(", ", namedTypeSymbol.TypeParameters.Select(typeParameterSymbol => typeParameterSymbol.Name))}>";
}
