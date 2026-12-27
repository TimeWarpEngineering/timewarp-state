#region Purpose
// TWS0001 (error): a non-abstract IAction class, record or struct must be nested inside a type that implements
// IState.
#endregion

#region Design
// Resolve the two interfaces once per compilation. AllInterfaces includes inherited interfaces
// and base classes. One symbol action covers every declaration of a partial type.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class TimeWarpStateActionAnalyzer : DiagnosticAnalyzer
{
  public const string NestActionInStateDiagnosticId = "TWS0001";
  public const string IActionDefinition = "TimeWarp.Mediator.IAction";
  public const string IStateDefinition = "TimeWarp.State.IState";

  private static readonly LocalizableString TitleLocalizableString = "TimeWarp.State Action should be a nested type of its State";
  private static readonly LocalizableString MessageFormatLocalizableString = "The Action '{0}' is not a nested type of its State";
  private static readonly LocalizableString DescriptionLocalizableString = "TimeWarp.State Actions should be nested types of their corresponding States.";
  private const string Category = "TimeWarp.State";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      NestActionInStateDiagnosticId,
      TitleLocalizableString,
      MessageFormatLocalizableString,
      Category,
      DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: DescriptionLocalizableString
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      Compilation compilation = compilationStartAnalysisContext.Compilation;
      if (compilation.GetTypeByMetadataName(IActionDefinition) is not { } actionNamedTypeSymbol) return;
      INamedTypeSymbol? stateNamedTypeSymbol = compilation.GetTypeByMetadataName(IStateDefinition);

      compilationStartAnalysisContext.RegisterSymbolAction(symbolAnalysisContext =>
      {
        INamedTypeSymbol namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
        if (namedTypeSymbol.IsAbstract || namedTypeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct)
            || !namedTypeSymbol.AllInterfaces.Contains(actionNamedTypeSymbol, SymbolEqualityComparer.Default))
          return;

        for (INamedTypeSymbol? outerNamedTypeSymbol = namedTypeSymbol.ContainingType; outerNamedTypeSymbol is not null; outerNamedTypeSymbol = outerNamedTypeSymbol.ContainingType)
        {
          if (stateNamedTypeSymbol is not null && outerNamedTypeSymbol.AllInterfaces.Contains(stateNamedTypeSymbol, SymbolEqualityComparer.Default))
            return;
        }

        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, namedTypeSymbol.Locations[0], namedTypeSymbol.Name));
      }, SymbolKind.NamedType);
    });
  }
}
