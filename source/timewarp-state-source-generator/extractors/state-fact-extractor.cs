#region Purpose
// Turns one state type declaration into an equatable StateFact for the State manifest.
#endregion

#region Design
// Candidates are class and record declarations with a base list, the same narrow syntax filter Mediator's host
// candidates use. The transform keeps concrete types that implement TimeWarp.State.IState. A partial state is
// reported once, from its first declaration that carries a base list.
// CloneKind: "cloneable" when the state implements ICloneable (the clone emitter skips it and ICloneable wins at
// runtime), otherwise "generated". The clone plan is still the authority on what is emitted. This is the manifest's
// summary only.
// Generic states are kept under their metadata name (BoxState`1), the name the runtime and telemetry use.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class StateFactExtractor
{
  public static bool IsCandidateSyntax(SyntaxNode syntaxNode) =>
    syntaxNode is ClassDeclarationSyntax { BaseList: not null } or RecordDeclarationSyntax { BaseList: not null, ClassOrStructKeyword.ValueText: not "struct" };

  public static StateFact? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(generatorSyntaxContext.Node, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return null;
    if (namedTypeSymbol.IsAbstract || namedTypeSymbol.TypeKind != TypeKind.Class) return null;

    INamedTypeSymbol? stateInterfaceNamedTypeSymbol = generatorSyntaxContext.SemanticModel.Compilation.GetTypeByMetadataName(StateSymbolFacts.StateInterfaceMetadataName);
    if (stateInterfaceNamedTypeSymbol is null || !StateSymbolFacts.ImplementsState(namedTypeSymbol, stateInterfaceNamedTypeSymbol)) return null;

    SyntaxReference? syntaxReference = namedTypeSymbol.DeclaringSyntaxReferences
      .FirstOrDefault(syntaxReference => syntaxReference.GetSyntax(cancellationToken) is TypeDeclarationSyntax { BaseList: not null });
    if (syntaxReference is null || syntaxReference.SyntaxTree != generatorSyntaxContext.Node.SyntaxTree || syntaxReference.Span != generatorSyntaxContext.Node.Span) return null;

    bool cloneable = namedTypeSymbol.AllInterfaces.Any(candidateNamedTypeSymbol => candidateNamedTypeSymbol.ToDisplayString() == "System.ICloneable");
    return new StateFact(StateSymbolFacts.FullMetadataName(namedTypeSymbol), namedTypeSymbol.MetadataName, cloneable ? "cloneable" : "generated");
  }
}
