#region Purpose
// TWS0009 checks that the store can create each concrete State<T> descendant through dependency injection.
#endregion

#region Design
// DI considers public instance constructors and can use explicit defaults for missing services.
// Check parameter shapes here. Only the application knows which reference services it registers.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StateImplementationAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWS0009";

  private static readonly LocalizableString TitleLocalizableString = "State needs a public constructor for dependency injection";
  private static readonly LocalizableString MessageFormatLocalizableString = "The state implementation '{0}' must have a public constructor that dependency injection can call";
  private static readonly LocalizableString DescriptionLocalizableString = "Provide a public parameterless constructor or inject services. Required value types, strings and by-reference parameters prevent state creation.";
  private const string Category = "Design";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor = new(DiagnosticId, TitleLocalizableString, MessageFormatLocalizableString, Category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: DescriptionLocalizableString);

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get { return ImmutableArray.Create(RuleDiagnosticDescriptor); } }

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();

    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      INamedTypeSymbol? namedTypeSymbol = StateSymbolFacts.GetTimeWarpStateType(compilationStartAnalysisContext.Compilation);
      if (namedTypeSymbol is null)
        return;

      compilationStartAnalysisContext.RegisterSymbolAction(
        symbolAnalysisContext => AnalyzeSymbol(symbolAnalysisContext, namedTypeSymbol),
        SymbolKind.NamedType);
    });
  }

  private static void AnalyzeSymbol(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol timeWarpStateNamedTypeSymbol)
  {
    INamedTypeSymbol namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;

    if (namedTypeSymbol.IsAbstract)
      return;

    if (!StateSymbolFacts.DerivesFromTimeWarpState(namedTypeSymbol, timeWarpStateNamedTypeSymbol))
      return;

    if (!namedTypeSymbol.InstanceConstructors.Any(IsInjectableConstructor))
    {
      Diagnostic diagnostic = Diagnostic.Create(RuleDiagnosticDescriptor, namedTypeSymbol.Locations[0], namedTypeSymbol.Name);
      symbolAnalysisContext.ReportDiagnostic(diagnostic);
    }
  }

  private static bool IsInjectableConstructor(IMethodSymbol methodSymbol) =>
    methodSymbol.DeclaredAccessibility == Accessibility.Public
    && methodSymbol.Parameters.All
    (
      parameterSymbol => parameterSymbol.RefKind == RefKind.None
        && (parameterSymbol.HasExplicitDefaultValue
          || (parameterSymbol.Type.IsReferenceType && parameterSymbol.Type.SpecialType != SpecialType.System_String))
    );
}
