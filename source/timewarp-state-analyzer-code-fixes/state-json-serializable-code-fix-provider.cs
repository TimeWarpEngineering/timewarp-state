#region Purpose
// Code fix for TWS0013: writes the missing [JsonSerializable(typeof(State))] line into user source, or creates a
// JsonSerializerContext when the project has none.
#endregion

#region Design
// User source is the only place System.Text.Json's generator can see, so the fix edits it rather than generating.
// One action per context declared in the project (sorted by name). The attribute goes after the last attribute list
// on the context's first non-generated declaration; trivia is copied from that declaration so the line matches the
// file's indentation and line endings. The typeof argument is written fully qualified with Simplifier.Annotation, so
// the code action's post-processing shortens it to what the file's usings allow.
// With no context, the fix adds state-json-context.cs (kebab-case, TimeWarp convention) beside the state's file,
// declaring internal sealed partial StateJsonContext in the state's namespace. Wiring it as TypeInfoResolver stays the
// developer's one line in AddTimeWarpState; the generated summary says so.

// Batch fixing would race one edit per state against the same context declaration.
// generated (for example the System.Text.Json half of the partial)
// The declaration's leading trivia (doc comment, indentation) moves to the new first line.
// A public state gets a public context so a host project (hosted WASM server, Auto/prerender server) can wire it as
// TypeInfoResolver. A non-public state keeps the context internal: a public context exposing JsonTypeInfo for an
// internal type would not compile.
// Shorten typeof(global::Ns.State) to what the new file's namespace allows.
#endregion

namespace TimeWarp.State.Analyzer.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StateJsonSerializableCodeFixProvider))]
[Shared]
public sealed class StateJsonSerializableCodeFixProvider : CodeFixProvider
{
  public const string NewContextName = "StateJsonContext";
  public const string NewContextFileName = "state-json-context.cs";

  private const string JsonSerializableAttributeName = "global::System.Text.Json.Serialization.JsonSerializable";

  public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(StateJsonSerializableAnalyzer.DiagnosticId);

  public override FixAllProvider? GetFixAllProvider() => null;

  public override async Task RegisterCodeFixesAsync(CodeFixContext context)
  {
    Document document = context.Document;
    SyntaxNode? syntaxNode = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
    SemanticModel? semanticModel = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
    if (syntaxNode is null || semanticModel is null)
      return;

    Diagnostic diagnostic = context.Diagnostics[0];
    TypeDeclarationSyntax? typeDeclarationSyntax = syntaxNode.FindToken(diagnostic.Location.SourceSpan.Start).Parent?
      .AncestorsAndSelf()
      .OfType<TypeDeclarationSyntax>()
      .FirstOrDefault();
    if (typeDeclarationSyntax is null)
      return;

    if (semanticModel.GetDeclaredSymbol(typeDeclarationSyntax, context.CancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return;

    INamedTypeSymbol? jsonSerializerContextNamedTypeSymbol = semanticModel.Compilation
      .GetTypeByMetadataName(StateJsonSerializableAnalyzer.JsonSerializerContextMetadataName);
    if (jsonSerializerContextNamedTypeSymbol is null)
      return;

    string stateTypeName = namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string stateShortName = namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
    Solution solution = document.Project.Solution;

    List<(INamedTypeSymbol Context, Document ContextDocument, TypeDeclarationSyntax Declaration)> targets = [];
    foreach (INamedTypeSymbol contextTypeNamedTypeSymbol in FindContexts(semanticModel.Compilation.Assembly.GlobalNamespace, jsonSerializerContextNamedTypeSymbol))
    {
      foreach (SyntaxReference syntaxReference in contextTypeNamedTypeSymbol.DeclaringSyntaxReferences)
      {
        Document? contextDocument = solution.GetDocument(syntaxReference.SyntaxTree);
        if (contextDocument is null)
          continue;

        if (await syntaxReference.GetSyntaxAsync(context.CancellationToken).ConfigureAwait(false) is TypeDeclarationSyntax declarationTypeDeclarationSyntax)
        {
          targets.Add((contextTypeNamedTypeSymbol, contextDocument, declarationTypeDeclarationSyntax));
          break;
        }
      }
    }

    if (targets.Count == 0)
    {
      context.RegisterCodeFix
      (
        CodeAction.Create
        (
          $"Create {NewContextName} with [JsonSerializable(typeof({stateShortName}))]",
          cancellationToken => CreateContextAsync(document, namedTypeSymbol, stateTypeName, cancellationToken),
          equivalenceKey: nameof(CreateContextAsync)
        ),
        diagnostic
      );
      return;
    }

    foreach ((INamedTypeSymbol contextType2NamedTypeSymbol, Document contextDocument, TypeDeclarationSyntax declaration2TypeDeclarationSyntax) in targets.OrderBy(target => target.Context.Name, StringComparer.Ordinal))
    {
      context.RegisterCodeFix
      (
        CodeAction.Create
        (
          $"Add [JsonSerializable(typeof({stateShortName}))] to {contextType2NamedTypeSymbol.Name}",
          cancellationToken => AddAttributeAsync(contextDocument, declaration2TypeDeclarationSyntax.Span, stateTypeName, cancellationToken),
          equivalenceKey: nameof(AddAttributeAsync) + contextType2NamedTypeSymbol.ToDisplayString()
        ),
        diagnostic
      );
    }
  }

  private static async Task<Document> AddAttributeAsync
  (
    Document contextDocument,
    TextSpan textSpan,
    string stateTypeName,
    CancellationToken cancellationToken
  )
  {
    SyntaxNode? syntaxNode = await contextDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
    TypeDeclarationSyntax? typeDeclarationSyntax = syntaxNode?.FindNode(textSpan).AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault();
    if (syntaxNode is null || typeDeclarationSyntax is null)
      return contextDocument;

    SyntaxTrivia syntaxTrivia = FindEndOfLine(syntaxNode);
    AttributeListSyntax attributeListSyntax = CreateAttributeList(stateTypeName);
    TypeDeclarationSyntax newDeclarationTypeDeclarationSyntax;

    if (typeDeclarationSyntax.AttributeLists.Count > 0)
    {
      AttributeListSyntax lastAttributeListSyntax = typeDeclarationSyntax.AttributeLists.Last();
      attributeListSyntax = attributeListSyntax
        .WithLeadingTrivia(Indentation(lastAttributeListSyntax.GetLeadingTrivia()))
        .WithTrailingTrivia(lastAttributeListSyntax.GetTrailingTrivia());
      newDeclarationTypeDeclarationSyntax = typeDeclarationSyntax.WithAttributeLists(typeDeclarationSyntax.AttributeLists.Add(attributeListSyntax));
    }
    else
    {
      SyntaxTriviaList syntaxTriviaList = typeDeclarationSyntax.GetLeadingTrivia();
      attributeListSyntax = attributeListSyntax
        .WithLeadingTrivia(syntaxTriviaList)
        .WithTrailingTrivia(syntaxTrivia);
      newDeclarationTypeDeclarationSyntax = typeDeclarationSyntax
        .WithoutLeadingTrivia()
        .WithLeadingTrivia(Indentation(syntaxTriviaList))
        .WithAttributeLists(SyntaxFactory.SingletonList(attributeListSyntax));
    }

    return contextDocument.WithSyntaxRoot(syntaxNode.ReplaceNode(typeDeclarationSyntax, newDeclarationTypeDeclarationSyntax));
  }

  private static async Task<Solution> CreateContextAsync
  (
    Document stateDocument,
    INamedTypeSymbol namedTypeSymbol,
    string stateTypeName,
    CancellationToken cancellationToken
  )
  {
    SyntaxNode? syntaxNode = await stateDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
    string newLine = syntaxNode is null ? "\n" : FindEndOfLine(syntaxNode).ToFullString();
    bool fileScopedNamespace = stateDocument.Project.ParseOptions is CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp10 };
    string? namespaceName = namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString()
      : null;

    string indent = namespaceName is not null && !fileScopedNamespace ? "  " : "";
    StringBuilder stringBuilder = new();
    stringBuilder.Append("using System.Text.Json.Serialization;").Append(newLine).Append(newLine);
    if (namespaceName is not null)
    {
      stringBuilder.Append("namespace ").Append(namespaceName);
      stringBuilder.Append(fileScopedNamespace ? ";" + newLine + newLine : newLine + "{" + newLine);
    }

    stringBuilder.Append(indent).Append("/// <summary>").Append(newLine);
    stringBuilder.Append(indent).Append("/// Source-generated JSON type info for TimeWarp.State persistence and telemetry snapshots. Wire it with").Append(newLine);
    stringBuilder.Append(indent).Append("/// <c>AddTimeWarpState(options => options.JsonSerializerOptions.TypeInfoResolver = ").Append(NewContextName).Append(".Default)</c>.").Append(newLine);
    stringBuilder.Append(indent).Append("/// </summary>").Append(newLine);
    stringBuilder.Append(indent).Append("[JsonSerializable(typeof(").Append(stateTypeName).Append("))]").Append(newLine);
    string accessibility = IsEffectivelyPublic(namedTypeSymbol) ? "public" : "internal";
    stringBuilder.Append(indent).Append(accessibility).Append(" sealed partial class ").Append(NewContextName).Append(" : JsonSerializerContext").Append(newLine);
    stringBuilder.Append(indent).Append('{').Append(newLine);
    stringBuilder.Append(indent).Append('}').Append(newLine);
    if (namespaceName is not null && !fileScopedNamespace)
      stringBuilder.Append('}').Append(newLine);

    Project project = stateDocument.Project;
    string fileName = UniqueFileName(project, stateDocument.Folders);
    string? filePath = stateDocument.FilePath is { } stateFilePath && System.IO.Path.GetDirectoryName(stateFilePath) is { } directory
      ? System.IO.Path.Combine(directory, fileName)
      : null;

    Document newDocument = project.AddDocument(fileName, stringBuilder.ToString(), stateDocument.Folders, filePath);
    SyntaxNode? newRootSyntaxNode = await newDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
    if (newRootSyntaxNode is null)
      return newDocument.Project.Solution;

    SyntaxNode annotatedRootSyntaxNode = newRootSyntaxNode.ReplaceNodes
    (
      newRootSyntaxNode.DescendantNodes().OfType<TypeOfExpressionSyntax>(),
      (_, typeOfExpressionSyntax) => typeOfExpressionSyntax.WithType(typeOfExpressionSyntax.Type.WithAdditionalAnnotations(Simplifier.Annotation))
    );
    return newDocument.WithSyntaxRoot(annotatedRootSyntaxNode).Project.Solution;
  }

  private static bool IsEffectivelyPublic(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? typeNamedTypeSymbol = namedTypeSymbol; typeNamedTypeSymbol is not null; typeNamedTypeSymbol = typeNamedTypeSymbol.ContainingType)
    {
      if (typeNamedTypeSymbol.DeclaredAccessibility != Accessibility.Public)
        return false;
    }

    return true;
  }

  private static string UniqueFileName(Project project, IReadOnlyList<string> folders)
  {
    HashSet<string> existing = new
    (
      project.Documents.Where(document => document.Folders.SequenceEqual(folders)).Select(document => document.Name),
      StringComparer.OrdinalIgnoreCase
    );

    string baseName = System.IO.Path.GetFileNameWithoutExtension(NewContextFileName);
    string fileName = NewContextFileName;
    for (int suffix = 2; existing.Contains(fileName); suffix++)
      fileName = $"{baseName}-{suffix}.cs";

    return fileName;
  }

  private static AttributeListSyntax CreateAttributeList(string stateTypeName)
  {
    AttributeSyntax attributeSyntax = SyntaxFactory.Attribute
    (
      SyntaxFactory.ParseName(JsonSerializableAttributeName).WithAdditionalAnnotations(Simplifier.Annotation),
      SyntaxFactory.AttributeArgumentList
      (
        SyntaxFactory.SingletonSeparatedList
        (
          SyntaxFactory.AttributeArgument
          (
            SyntaxFactory.TypeOfExpression
            (
              SyntaxFactory.ParseTypeName(stateTypeName).WithAdditionalAnnotations(Simplifier.Annotation)
            )
          )
        )
      )
    );

    return SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(attributeSyntax));
  }

  private static SyntaxTriviaList Indentation(SyntaxTriviaList syntaxTriviaList)
  {
    SyntaxTrivia syntaxTrivia = syntaxTriviaList.LastOrDefault();
    return syntaxTrivia.IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(syntaxTrivia) : SyntaxFactory.TriviaList();
  }

  private static SyntaxTrivia FindEndOfLine(SyntaxNode syntaxNode)
  {
    SyntaxTrivia syntaxTrivia = syntaxNode.DescendantTrivia().FirstOrDefault(syntaxTrivia => syntaxTrivia.IsKind(SyntaxKind.EndOfLineTrivia));
    return syntaxTrivia.IsKind(SyntaxKind.EndOfLineTrivia) ? syntaxTrivia : SyntaxFactory.EndOfLine("\n");
  }

  private static IEnumerable<INamedTypeSymbol> FindContexts(INamespaceSymbol namespaceSymbol, INamedTypeSymbol namedTypeSymbol)
  {
    foreach (INamespaceOrTypeSymbol namespaceOrTypeSymbol in namespaceSymbol.GetMembers())
    {
      if (namespaceOrTypeSymbol is INamespaceSymbol childNamespaceNamespaceSymbol)
      {
        foreach (INamedTypeSymbol contextNamedTypeSymbol in FindContexts(childNamespaceNamespaceSymbol, namedTypeSymbol))
          yield return contextNamedTypeSymbol;
      }
      else if (namespaceOrTypeSymbol is INamedTypeSymbol typeNamedTypeSymbol)
      {
        foreach (INamedTypeSymbol context2NamedTypeSymbol in FindContextTypes(typeNamedTypeSymbol, namedTypeSymbol))
          yield return context2NamedTypeSymbol;
      }
    }
  }

  private static IEnumerable<INamedTypeSymbol> FindContextTypes(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol jsonSerializerContextNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, jsonSerializerContextNamedTypeSymbol))
      {
        yield return namedTypeSymbol;
        break;
      }
    }

    foreach (INamedTypeSymbol nestedTypeNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      foreach (INamedTypeSymbol contextNamedTypeSymbol in FindContextTypes(nestedTypeNamedTypeSymbol, jsonSerializerContextNamedTypeSymbol))
        yield return contextNamedTypeSymbol;
    }
  }
}
