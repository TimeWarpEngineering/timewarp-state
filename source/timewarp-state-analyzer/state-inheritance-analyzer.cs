#region Purpose
// Analyzer for State<T> subclasses: T must be the derived class itself (error), except an abstract class whose
// type argument is its own self-constrained type parameter. Non-abstract subclasses should be sealed (warning).
#endregion

#region Design
// An abstract intermediate such as TimeWarpCacheableState<TState> : State<TState> where TState :
// TimeWarpCacheableState<TState> is allowed. A concrete class, including a concrete generic with the same shape,
// still reports TWS0010. The check looks at the type parameter's constraint types.
// Analyze each symbol once. The constructed State<T> base supplies T after all intermediate substitutions.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StateInheritanceAnalyzer : DiagnosticAnalyzer
{
  public const string InheritanceDiagnosticId = "TWS0010";
  public const string SealedDiagnosticId = "TWS0011";

  private static readonly LocalizableString InheritanceTitleLocalizableString = "Incorrect State<T> inheritance";
  private static readonly LocalizableString InheritanceMessageFormatLocalizableString = "The type argument for State<T> must be the derived class itself";
  private static readonly LocalizableString InheritanceDescriptionLocalizableString = "When inheriting from State<T>, T must be the name of the derived class.";
  private const string Category = "Design";

  private static readonly DiagnosticDescriptor InheritanceRuleDiagnosticDescriptor = new(InheritanceDiagnosticId, InheritanceTitleLocalizableString, InheritanceMessageFormatLocalizableString, Category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: InheritanceDescriptionLocalizableString);
  private static readonly LocalizableString SealedTitleLocalizableString = "Non-abstract State<T> class should be sealed";
  private static readonly LocalizableString SealedMessageFormatLocalizableString = "The class '{0}' inheriting from State<T> should be sealed";
  private static readonly LocalizableString SealedDescriptionLocalizableString = "Non-abstract classes inheriting from State<T> should be sealed to prevent further inheritance.";
  private static readonly DiagnosticDescriptor SealedRuleDiagnosticDescriptor = new(SealedDiagnosticId, SealedTitleLocalizableString, SealedMessageFormatLocalizableString, Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: SealedDescriptionLocalizableString);

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(InheritanceRuleDiagnosticDescriptor, SealedRuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      INamedTypeSymbol? namedTypeSymbol = StateSymbolFacts.GetTimeWarpStateType(compilationStartAnalysisContext.Compilation);
      if (namedTypeSymbol is null)
        return;

      compilationStartAnalysisContext.RegisterSymbolAction
      (
        symbolAnalysisContext => AnalyzeSymbol(symbolAnalysisContext, namedTypeSymbol),
        SymbolKind.NamedType
      );
    });
  }

  private static void AnalyzeSymbol(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol timeWarpStateNamedTypeSymbol)
  {
    INamedTypeSymbol namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    if (!StateSymbolFacts.DerivesFromTimeWarpState(namedTypeSymbol, timeWarpStateNamedTypeSymbol, out ITypeSymbol? stateTypeSymbol)
      || stateTypeSymbol is null)
      return;

    if (!SymbolEqualityComparer.Default.Equals(stateTypeSymbol, namedTypeSymbol)
      && !IsAbstractSelfConstrainedIntermediate(namedTypeSymbol, stateTypeSymbol))
    {
      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(InheritanceRuleDiagnosticDescriptor, namedTypeSymbol.Locations[0]));
    }

    if (namedTypeSymbol is { IsAbstract: false, IsSealed: false })
    {
      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(SealedRuleDiagnosticDescriptor, namedTypeSymbol.Locations[0], namedTypeSymbol.Name));
    }
  }

  private static bool IsAbstractSelfConstrainedIntermediate(INamedTypeSymbol namedTypeSymbol, ITypeSymbol typeSymbol)
  {
    if (!namedTypeSymbol.IsAbstract)
      return false;

    if (typeSymbol is not ITypeParameterSymbol typeParameterSymbol)
      return false;

    if (!SymbolEqualityComparer.Default.Equals(typeParameterSymbol.ContainingType, namedTypeSymbol))
      return false;

    foreach (ITypeSymbol constraintTypeTypeSymbol in typeParameterSymbol.ConstraintTypes)
    {
      if (constraintTypeTypeSymbol is not INamedTypeSymbol constraintNamedTypeNamedTypeSymbol)
        continue;

      if (!SymbolEqualityComparer.Default.Equals(constraintNamedTypeNamedTypeSymbol.OriginalDefinition, namedTypeSymbol))
        continue;

      if
      (
        typeParameterSymbol.Ordinal < constraintNamedTypeNamedTypeSymbol.TypeArguments.Length
        && SymbolEqualityComparer.Default.Equals
        (
          constraintNamedTypeNamedTypeSymbol.TypeArguments[typeParameterSymbol.Ordinal],
          typeParameterSymbol
        )
      )
      {
        return true;
      }
    }

    return false;
  }
}
