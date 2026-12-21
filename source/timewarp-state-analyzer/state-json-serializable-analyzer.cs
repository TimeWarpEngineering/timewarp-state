#region Purpose
// TWS0013 (warning): a concrete TimeWarp.State state that persistence or telemetry snapshots serialize is not listed
// by any JsonSerializerContext in the project, so it has no source-generated JsonTypeInfo.
#endregion

#region Design
// System.Text.Json's generator only reads user source, so TimeWarp cannot generate the [JsonSerializable] line. This
// rule reports the gap and StateJsonSerializableCodeFixProvider (separate assembly) writes the line.
// Reasons:
// - Persistence: the state has [PersistentState]. Persistence falls back to the reflection resolver when the project
//   declares no context, so this reason fires only once at least one context exists.
// - Telemetry: the project references TimeWarp.State.Telemetry. Snapshots skip a state whose TypeInfoResolver returns
//   null and have no reflection fallback, so this reason fires with or without a context.
// Contexts are found by walking the source assembly's types once per compilation (lazy), so the diagnostic is a normal
// symbol diagnostic (editor squiggle and light bulb) rather than a compilation-end one. Only contexts declared in this
// project count; a context in another project cannot be seen and is out of scope.
// Abstract and open generic states are skipped: neither can be listed with typeof(X).
// The State<T> check goes through StateSymbolFacts, the same linked source the other analyzers use.

// Diagnostic property: "true" when the project declares at least one JsonSerializerContext.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StateJsonSerializableAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWS0013";

  public const string HasContextPropertyKey = "HasJsonSerializerContext";

  public const string JsonSerializerContextMetadataName = "System.Text.Json.Serialization.JsonSerializerContext";
  public const string JsonSerializableAttributeMetadataName = "System.Text.Json.Serialization.JsonSerializableAttribute";
  public const string PersistentStateAttributeMetadataName = "TimeWarp.Features.Persistence.PersistentStateAttribute";
  public const string TelemetryOptionsMetadataName = "TimeWarp.State.Telemetry.TimeWarpStateTelemetryOptions";

  private const string PersistenceReason = "persistence";
  private const string TelemetryReason = "telemetry snapshots";

  private static readonly LocalizableString TitleLocalizableString = "State needs a [JsonSerializable] entry in a JsonSerializerContext";
  private static readonly LocalizableString MessageFormatLocalizableString = "The state '{0}' is serialized by {1} but no JsonSerializerContext in this project lists it; add [JsonSerializable(typeof({0}))]";
  private static readonly LocalizableString DescriptionLocalizableString =
    "Persistence and telemetry snapshots read JsonTypeInfo from TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver. " +
    "Telemetry silently skips a state with no type info, and persistence needs it under trimming and AOT. " +
    "List the state on a JsonSerializerContext and set that context as the TypeInfoResolver.";
  private const string Category = "Design";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor = new
  (
    DiagnosticId,
    TitleLocalizableString,
    MessageFormatLocalizableString,
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: DescriptionLocalizableString
  );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get { return ImmutableArray.Create(RuleDiagnosticDescriptor); } }

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();

    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      Compilation compilation = compilationStartAnalysisContext.Compilation;
      INamedTypeSymbol? namedTypeSymbol = StateSymbolFacts.GetTimeWarpStateType(compilation);
      INamedTypeSymbol? jsonSerializerContextNamedTypeSymbol = compilation.GetTypeByMetadataName(JsonSerializerContextMetadataName);
      INamedTypeSymbol? jsonSerializableAttributeNamedTypeSymbol = compilation.GetTypeByMetadataName(JsonSerializableAttributeMetadataName);
      if (namedTypeSymbol is null || jsonSerializerContextNamedTypeSymbol is null || jsonSerializableAttributeNamedTypeSymbol is null)
        return;

      INamedTypeSymbol? persistentStateAttributeNamedTypeSymbol = compilation.GetTypeByMetadataName(PersistentStateAttributeMetadataName);
      bool telemetryReferenced = compilation.GetTypeByMetadataName(TelemetryOptionsMetadataName) is not null;

      Lazy<ContextIndex> lazy = new
      (
        () => ContextIndex.Build(compilation.Assembly.GlobalNamespace, jsonSerializerContextNamedTypeSymbol, jsonSerializableAttributeNamedTypeSymbol),
        isThreadSafe: true
      );

      compilationStartAnalysisContext.RegisterSymbolAction
      (
        symbolAnalysisContext => AnalyzeSymbol(symbolAnalysisContext, namedTypeSymbol, persistentStateAttributeNamedTypeSymbol, telemetryReferenced, lazy),
        SymbolKind.NamedType
      );
    });
  }

  private static void AnalyzeSymbol
  (
    SymbolAnalysisContext symbolAnalysisContext,
    INamedTypeSymbol namedTypeSymbol,
    INamedTypeSymbol? persistentStateAttributeNamedTypeSymbol,
    bool telemetryReferenced,
    Lazy<ContextIndex> lazy
  )
  {
    INamedTypeSymbol stateNamedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;

    if (stateNamedTypeSymbol.TypeKind != TypeKind.Class || stateNamedTypeSymbol.IsAbstract || stateNamedTypeSymbol.IsUnboundGenericType || stateNamedTypeSymbol.TypeParameters.Length > 0)
      return;

    if (!StateSymbolFacts.InheritsFromTimeWarpState(stateNamedTypeSymbol.BaseType, namedTypeSymbol))
      return;

    bool persistent = persistentStateAttributeNamedTypeSymbol is not null && HasAttribute(stateNamedTypeSymbol, persistentStateAttributeNamedTypeSymbol);
    if (!persistent && !telemetryReferenced)
      return;

    ContextIndex contextIndex = lazy.Value;
    if (contextIndex.ListedTypes.Contains(stateNamedTypeSymbol))
      return;

    bool persistenceReason = persistent && contextIndex.HasContext;
    if (!persistenceReason && !telemetryReferenced)
      return;

    string reason = persistenceReason && telemetryReferenced
      ? PersistenceReason + " and " + TelemetryReason
      : persistenceReason ? PersistenceReason : TelemetryReason;

    ImmutableDictionary<string, string?> properties = ImmutableDictionary<string, string?>.Empty
      .Add(HasContextPropertyKey, contextIndex.HasContext ? "true" : "false");

    symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, stateNamedTypeSymbol.Locations[0], properties, stateNamedTypeSymbol.Name, reason));
  }

  private static bool HasAttribute(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol attributeTypeNamedTypeSymbol) =>
    namedTypeSymbol.GetAttributes().Any(attributeData => SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, attributeTypeNamedTypeSymbol));

  private sealed class ContextIndex
  {
    public bool HasContext { get; }
    public ImmutableHashSet<ITypeSymbol> ListedTypes { get; }

    private ContextIndex(bool hasContext, ImmutableHashSet<ITypeSymbol> listedTypes)
    {
      HasContext = hasContext;
      ListedTypes = listedTypes;
    }

    public static ContextIndex Build
    (
      INamespaceSymbol namespaceSymbol,
      INamedTypeSymbol namedTypeSymbol,
      INamedTypeSymbol jsonSerializableAttributeNamedTypeSymbol
    )
    {
      bool hasContext = false;
      ImmutableHashSet<ITypeSymbol>.Builder builder = ImmutableHashSet.CreateBuilder<ITypeSymbol>(SymbolEqualityComparer.Default);

      foreach (INamedTypeSymbol typeNamedTypeSymbol in GetAllTypes(namespaceSymbol))
      {
        if (!DerivesFrom(typeNamedTypeSymbol, namedTypeSymbol))
          continue;

        hasContext = true;
        foreach (AttributeData attributeData in typeNamedTypeSymbol.GetAttributes())
        {
          if (!SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, jsonSerializableAttributeNamedTypeSymbol))
            continue;

          if (attributeData.ConstructorArguments.Length > 0 && attributeData.ConstructorArguments[0].Value is ITypeSymbol typeSymbol)
            builder.Add(typeSymbol);
        }
      }

      return new ContextIndex(hasContext, builder.ToImmutable());
    }

    private static bool DerivesFrom(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol baseTypeNamedTypeSymbol)
    {
      for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
      {
        if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, baseTypeNamedTypeSymbol))
          return true;
      }

      return false;
    }

    private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol namespaceSymbol)
    {
      foreach (INamespaceOrTypeSymbol namespaceOrTypeSymbol in namespaceSymbol.GetMembers())
      {
        if (namespaceOrTypeSymbol is INamespaceSymbol childNamespaceNamespaceSymbol)
        {
          foreach (INamedTypeSymbol namedTypeSymbol in GetAllTypes(childNamespaceNamespaceSymbol))
            yield return namedTypeSymbol;
        }
        else if (namespaceOrTypeSymbol is INamedTypeSymbol typeNamedTypeSymbol)
        {
          foreach (INamedTypeSymbol nestedNamedTypeSymbol in GetSelfAndNestedTypes(typeNamedTypeSymbol))
            yield return nestedNamedTypeSymbol;
        }
      }
    }

    private static IEnumerable<INamedTypeSymbol> GetSelfAndNestedTypes(INamedTypeSymbol namedTypeSymbol)
    {
      yield return namedTypeSymbol;
      foreach (INamedTypeSymbol nestedTypeNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
      {
        foreach (INamedTypeSymbol nestedNamedTypeSymbol in GetSelfAndNestedTypes(nestedTypeNamedTypeSymbol))
          yield return nestedNamedTypeSymbol;
      }
    }
  }
}
