#region Purpose
// TWS0001 (error): a non-abstract IAction class, record or struct must be nested inside a type that implements
// IState.
#endregion

#region Design
// Checks IAction through the base-type chain and IState on any enclosing type, comparing by display-name strings.

// This analyzer only concerns itself with type declarations (classes, structs, records).
// Recursively check if any base class implements IAction
// Check all ancestor classes.
// Look at the interfaces the class implements. If it implements IState, return true.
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
    context.RegisterSyntaxNodeAction(AnalyzeTypeDeclaration, SyntaxKind.ClassDeclaration);
    context.RegisterSyntaxNodeAction(AnalyzeTypeDeclaration, SyntaxKind.RecordDeclaration);
    context.RegisterSyntaxNodeAction(AnalyzeTypeDeclaration, SyntaxKind.StructDeclaration);
  }

  private static void AnalyzeTypeDeclaration(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext)
  {
    if (syntaxNodeAnalysisContext.Node is not TypeDeclarationSyntax typeDeclarationSyntax) return;

    if (!ImplementsIAction(syntaxNodeAnalysisContext, typeDeclarationSyntax)) return;

    if (typeDeclarationSyntax.Modifiers.Any(SyntaxKind.AbstractKeyword)) return;

    if (!IsNestedInIState(syntaxNodeAnalysisContext, typeDeclarationSyntax))
    {
      ReportDiagnostic(syntaxNodeAnalysisContext, typeDeclarationSyntax.Identifier);
    }
  }

  private static bool ImplementsIAction(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, TypeDeclarationSyntax typeDeclarationSyntax)
  {
    INamedTypeSymbol? namedTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetDeclaredSymbol(typeDeclarationSyntax);

    return ImplementsIAction(namedTypeSymbol);
  }

  private static bool ImplementsIAction(ITypeSymbol? typeSymbol)
  {
    if (typeSymbol == null)
    {
      return false;
    }

    return Enumerable.Any(typeSymbol.Interfaces, namedTypeSymbol => namedTypeSymbol.OriginalDefinition.ToString() == IActionDefinition) ||
      ImplementsIAction(typeSymbol.BaseType);
  }

  private static bool IsNestedInIState(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, TypeDeclarationSyntax typeDeclarationSyntax)
  {
    IEnumerable<TypeDeclarationSyntax> typeDeclarations = typeDeclarationSyntax.Ancestors().OfType<TypeDeclarationSyntax>();
    foreach (TypeDeclarationSyntax ancestorTypeDeclarationTypeDeclarationSyntax in typeDeclarations)
    {
      INamedTypeSymbol? namedTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetDeclaredSymbol(ancestorTypeDeclarationTypeDeclarationSyntax);
      if (namedTypeSymbol == null) continue;

      if (namedTypeSymbol.AllInterfaces.Any(interfaceNamedTypeSymbol => interfaceNamedTypeSymbol.ToDisplayString() == IStateDefinition))
        return true;
    }

    return false;
  }

  private static void ReportDiagnostic(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, SyntaxToken syntaxToken)
  {
    Diagnostic diagnostic = Diagnostic.Create(RuleDiagnosticDescriptor, syntaxToken.GetLocation(), syntaxToken.Text);
    syntaxNodeAnalysisContext.ReportDiagnostic(diagnostic);
  }
}
