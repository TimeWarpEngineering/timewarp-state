#region Purpose
// Turns one nested `*ActionSet.Action` declaration into an equatable ActionFact: the dispatch method model or its
// TWSG003 failure, the [CatalogAction] entry, the manifest entry, and the [Reducer] handler. ActionSetShape is analyzed
// once per action.
#endregion

#region Design
// Analyze determines which nested Actions are recognized. Only the first declaration of a partial Action
// produces a fact. A user method can supply dispatch, otherwise every failure becomes TWSG003.
// - Catalog: only with [CatalogAction] (CatalogActionFacts.FindAttribute), the shared placement rule, an analysis
//   without failure, and a user-declared method only when the executor's call binds (UserMethodCallable).
//   TWSG004 carries the reason on the attribute even when no state exists to receive an action fact.
// - Reducer handler: only with [Reducer] and a plan from ReducerFacts, the rule ReducerAnalyzer (TWS0014) shares. A
//   [Reducer] the rule rejects emits nothing here; the analyzer reports the reason.
// The manifest row exists for every action set whose parent implements IState. Method is the method name when the
// method exists, generated or hand-written. Parameters are the generated method's parameters. Catalog is the catalog
// name when there is an entry. Tracked means [TrackAction] is on the Action.
// Known limit, shared with the old generators: the transform reruns only when the Action's own tree changes, so
// [CatalogAction] added in another partial declaration's file shows up on that tree's next edit.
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

  public static (ActionFact? Fact, GeneratorDiagnosticInfo? Diagnostic) Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(generatorSyntaxContext.Node, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return default;

    if (namedTypeSymbol.DeclaringSyntaxReferences.FirstOrDefault() is not { } syntaxReference
        || syntaxReference.SyntaxTree != generatorSyntaxContext.Node.SyntaxTree
        || syntaxReference.Span != generatorSyntaxContext.Node.Span)
      return default;

    Compilation compilation = generatorSyntaxContext.SemanticModel.Compilation;
    ActionSetAnalysis? actionSetAnalysis = ActionSetShape.Analyze(namedTypeSymbol, compilation, cancellationToken);
    CatalogEntryModel? catalogEntryModel = GetCatalogEntry(namedTypeSymbol, actionSetAnalysis, compilation, out GeneratorDiagnosticInfo? catalogGeneratorDiagnosticInfo);
    if (actionSetAnalysis is null) return (null, catalogGeneratorDiagnosticInfo);

    (ActionSetMethodModel? actionSetMethodModel, GeneratorDiagnosticInfo? generatorDiagnosticInfo) =
      GetMethod(actionSetAnalysis, (TypeDeclarationSyntax)generatorSyntaxContext.Node);

    ActionFact actionFact = new
    (
      StateSymbolFacts.FullMetadataName(actionSetAnalysis.StateNamedTypeSymbol),
      actionSetMethodModel,
      generatorDiagnosticInfo,
      catalogEntryModel,
      GetManifest(actionSetAnalysis, catalogEntryModel, compilation),
      GetReducerHandler(namedTypeSymbol, compilation)
    );
    return (actionFact, catalogGeneratorDiagnosticInfo);
  }

  private static (ActionSetMethodModel? Method, GeneratorDiagnosticInfo? Diagnostic) GetMethod
  (
    ActionSetAnalysis actionSetAnalysis,
    TypeDeclarationSyntax typeDeclarationSyntax
  )
  {
    if (actionSetAnalysis.MethodDeclaredByUser) return (null, null);

    if (actionSetAnalysis.Failure is null) return (CreateMethodModel(actionSetAnalysis), null);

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

  private static CatalogEntryModel? GetCatalogEntry
  (
    INamedTypeSymbol namedTypeSymbol,
    ActionSetAnalysis? actionSetAnalysis,
    Compilation compilation,
    out GeneratorDiagnosticInfo? generatorDiagnosticInfo
  )
  {
    generatorDiagnosticInfo = null;
    if (compilation.GetTypeByMetadataName(CatalogActionFacts.AttributeMetadataName) is not { } catalogActionNamedTypeSymbol) return null;
    if (CatalogActionFacts.FindAttribute(namedTypeSymbol, catalogActionNamedTypeSymbol) is not { } attributeData) return null;
    if (!CatalogActionFacts.TryGetPlacement(namedTypeSymbol, out INamedTypeSymbol actionSetNamedTypeSymbol, out INamedTypeSymbol stateNamedTypeSymbol)) return null;
    string? failure = actionSetAnalysis switch
    {
      null when actionSetNamedTypeSymbol.TypeKind != TypeKind.Class => $"'{actionSetNamedTypeSymbol.Name}' must be a class",
      null => $"'{stateNamedTypeSymbol.Name}' does not implement IState",
      { MethodDeclaredByUser: true, UserMethodCallable: false } =>
        $"the catalog cannot call '{stateNamedTypeSymbol.Name}.{actionSetAnalysis.MethodName}' with the action parameters and trailing CancellationToken? externalCancellationToken. Provide an accessible instance method returning Task with that signature",
      _ => actionSetAnalysis.Failure
    };
    if (failure is not null)
    {
      generatorDiagnosticInfo = new GeneratorDiagnosticInfo
      (
        StateGeneratorDiagnostics.CannotCatalogActionId,
        LocationInfo.From(attributeData.ApplicationSyntaxReference?.GetSyntax().GetLocation()),
        new EquatableArray<string>([namedTypeSymbol.ToDisplayString(), failure])
      );
      return null;
    }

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
      MethodName: actionSetAnalysis!.MethodName,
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
