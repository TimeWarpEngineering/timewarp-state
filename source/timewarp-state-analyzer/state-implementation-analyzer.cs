#region Purpose
// TWS0009 (error): a concrete type deriving directly from State<T> must implement ICloneable or have a constructor
// the clone source generator can call.
#endregion

#region Design
// Resolves State<T> once per compilation and does nothing when it is absent. Abstract intermediates are exempt.
// An accessible constructor is public, or internal in this assembly. A parameterless constructor is not required.
// ICloneable is matched by interface name only. Unsupported members are TWSG002, not this rule.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StateImplementationAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWS0009";

  private static readonly LocalizableString TitleLocalizableString = "State implementation must implement ICloneable or have an accessible constructor";
  private static readonly LocalizableString MessageFormatLocalizableString = "The state implementation '{0}' must implement ICloneable or have a constructor the clone source generator can call";
  private static readonly LocalizableString DescriptionLocalizableString = "Concrete states need ICloneable or a public or same-assembly internal constructor so the clone source generator can construct a clone. Abstract states are exempt.";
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

    if (!StateSymbolFacts.IsTimeWarpState(namedTypeSymbol.BaseType, timeWarpStateNamedTypeSymbol))
      return;

    if (!ImplementsICloneable(namedTypeSymbol) && !HasAccessibleConstructor(namedTypeSymbol))
    {
      Diagnostic diagnostic = Diagnostic.Create(RuleDiagnosticDescriptor, namedTypeSymbol.Locations[0], namedTypeSymbol.Name);
      symbolAnalysisContext.ReportDiagnostic(diagnostic);
    }
  }

  private static bool ImplementsICloneable(INamedTypeSymbol namedTypeSymbol)
  {
    return namedTypeSymbol.AllInterfaces.Any(interfaceNamedTypeSymbol => interfaceNamedTypeSymbol.Name == "ICloneable");
  }

  private static bool HasAccessibleConstructor(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (IMethodSymbol methodSymbol in namedTypeSymbol.InstanceConstructors)
    {
      if (methodSymbol.Parameters.Any(parameterSymbol => parameterSymbol.RefKind != RefKind.None))
      {
        continue;
      }

      if (methodSymbol.DeclaredAccessibility == Accessibility.Public)
      {
        return true;
      }

      if (methodSymbol.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedOrInternal)
      {
        return true;
      }
    }

    return false;
  }
}
