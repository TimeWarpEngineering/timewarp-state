#region Purpose
// TWS0012 (error): a public property on a State<T> has a writable setter.
#endregion

#region Design
// Symbol-based. init-only setters are allowed, including positional record properties, which the
// compiler generates and GeneratedCodeAnalysisFlags.None would otherwise hide. Private, internal,
// private protected, and protected internal setters are allowed. A protected setter is allowed only
// on an abstract state. A public setter is not.
// Resolves State<T> once per compilation and walks the full base-type chain. Members declared on a
// base are not reported again on the derived type.

// Partial states are visited once per declaration. Report from the declaration that holds the property.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StateReadOnlyPublicPropertiesAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWS0012";

  private static readonly LocalizableString TitleLocalizableString = "Public property in State class should be read-only";
  private static readonly LocalizableString MessageFormatLocalizableString = "The public property '{0}' in State-derived class should be read-only";
  private static readonly LocalizableString DescriptionLocalizableString = "Public properties in classes inheriting from State should be read-only to enforce immutability.";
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

      compilationStartAnalysisContext.RegisterSyntaxNodeAction(
        syntaxNodeAnalysisContext => AnalyzeNode(syntaxNodeAnalysisContext, namedTypeSymbol),
        SyntaxKind.ClassDeclaration,
        SyntaxKind.RecordDeclaration);
    });
  }

  private static void AnalyzeNode(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, INamedTypeSymbol namedTypeSymbol)
  {
    if (syntaxNodeAnalysisContext.Node is not TypeDeclarationSyntax typeDeclarationSyntax)
      return;

    INamedTypeSymbol? typeNamedTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetDeclaredSymbol(typeDeclarationSyntax);
    if (typeNamedTypeSymbol is null || !StateSymbolFacts.InheritsFromTimeWarpState(typeNamedTypeSymbol, namedTypeSymbol))
      return;

    foreach (ISymbol symbol in typeNamedTypeSymbol.GetMembers())
    {
      if (symbol is not IPropertySymbol propertySymbol)
        continue;

      if (!SymbolEqualityComparer.Default.Equals(propertySymbol.ContainingType, typeNamedTypeSymbol))
        continue;

      if (propertySymbol.DeclaredAccessibility != Accessibility.Public)
        continue;

      IMethodSymbol? methodSymbol = propertySymbol.SetMethod;
      if (methodSymbol is null || methodSymbol.IsInitOnly)
        continue;

      if (IsAllowedSetter(methodSymbol, typeNamedTypeSymbol.IsAbstract))
        continue;

      Location? location = propertySymbol.Locations.FirstOrDefault
      (
        candidateLocation => candidateLocation.SourceTree == typeDeclarationSyntax.SyntaxTree
          && typeDeclarationSyntax.Span.Contains(candidateLocation.SourceSpan)
      );
      if (location is null)
        continue;

      syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, location, propertySymbol.Name));
    }
  }

  private static bool IsAllowedSetter(IMethodSymbol methodSymbol, bool isAbstractType) =>
    methodSymbol.DeclaredAccessibility switch
    {
      Accessibility.Private => true,
      Accessibility.Internal => true,
      Accessibility.ProtectedAndInternal => true,
      Accessibility.ProtectedOrInternal => true,
      Accessibility.Protected => isAbstractType,
      _ => false
    };
}
