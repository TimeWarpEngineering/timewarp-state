#region Purpose
// Analyzer for State<T> subclasses: T must be the derived class itself (error), except an abstract class whose
// type argument is its own self-constrained type parameter. Non-abstract subclasses should be sealed (warning).
#endregion

#region Design
// An abstract intermediate such as TimeWarpCacheableState<TState> : State<TState> where TState :
// TimeWarpCacheableState<TState> is allowed. A concrete class, including a concrete generic with the same shape,
// still reports TWS0010. The check looks at the type parameter's constraint types.
// Resolves State<T> once per compilation and does nothing when it is absent. Only the first base type in each class
// declaration is checked.

// Abstract class C<T> : State<T> where T : C<T> (the type argument slot of the constraint is T).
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

      compilationStartAnalysisContext.RegisterSyntaxNodeAction(
        syntaxNodeAnalysisContext => AnalyzeNode(syntaxNodeAnalysisContext, namedTypeSymbol),
        SyntaxKind.ClassDeclaration);
    });
  }

  private static void AnalyzeNode(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, INamedTypeSymbol namedTypeSymbol)
  {
    ClassDeclarationSyntax classDeclarationSyntax = (ClassDeclarationSyntax)syntaxNodeAnalysisContext.Node;
    BaseTypeSyntax? baseTypeSyntax = classDeclarationSyntax.BaseList?.Types.FirstOrDefault();

    if (baseTypeSyntax is null)
      return;

    INamedTypeSymbol? baseTypeSymbolNamedTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetSymbolInfo(baseTypeSyntax.Type).Symbol as INamedTypeSymbol;
    if (baseTypeSymbolNamedTypeSymbol is null || !StateSymbolFacts.IsTimeWarpState(baseTypeSymbolNamedTypeSymbol, namedTypeSymbol))
      return;

    ITypeSymbol? typeSymbol = baseTypeSymbolNamedTypeSymbol.TypeArguments.FirstOrDefault();
    if (typeSymbol is null)
      return;

    INamedTypeSymbol? derivedTypeSymbolNamedTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetDeclaredSymbol(classDeclarationSyntax);
    if (derivedTypeSymbolNamedTypeSymbol is null)
      return;

    if (!SymbolEqualityComparer.Default.Equals(typeSymbol, derivedTypeSymbolNamedTypeSymbol))
    {
      if (!IsAbstractSelfConstrainedIntermediate(derivedTypeSymbolNamedTypeSymbol, typeSymbol))
      {
        Diagnostic diagnostic = Diagnostic.Create(InheritanceRuleDiagnosticDescriptor, classDeclarationSyntax.Identifier.GetLocation());
        syntaxNodeAnalysisContext.ReportDiagnostic(diagnostic);
      }
    }

    if (derivedTypeSymbolNamedTypeSymbol is { IsAbstract: false, IsSealed: false })
    {
      Diagnostic sealedDiagnostic = Diagnostic.Create(SealedRuleDiagnosticDescriptor, classDeclarationSyntax.Identifier.GetLocation(), derivedTypeSymbolNamedTypeSymbol.Name);
      syntaxNodeAnalysisContext.ReportDiagnostic(sealedDiagnostic);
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
