#region Purpose
// Single parse of an *ActionSet.Action's construction shape, shared by the ActionSet method generator
// (State.Method(args, ct)) and the action catalog generator (descriptor + executor).
#endregion

#region Design
// Works on the Action symbol, so a partial Action, a record and a primary constructor all read the same way.
// Constructor choice, in order, for a record or struct Action:
//   1. the primary constructor (struct primary constructor, or a positional record);
//   2. the first explicit instance constructor in source order;
//   3. none, which means no constructor arguments.
// A plain (non-record) class Action swaps 1 and 2: the first explicit instance constructor, then the primary
// constructor. The pre-141 parser always took the first explicit constructor, so a class with both kept that
// signature and must keep it (review round 1, M2). A class with only a primary constructor used to be CS7036, so
// reading it there changes nothing that compiled.
// Static constructors and implicit ones (the default constructor, a record's copy constructor) are never chosen.
// `required` members of the Action and its bases become parameters too, unless the chosen constructor has
// [SetsRequiredMembers]. They are set with an object initializer. Before this change such an Action produced
// CS9035, so adding them breaks nothing. Plain `init` properties that are not `required` stay out: adding them would
// change the signature of a method that compiles today (for example the test app's IncrementCount()).
// Type keeps the reference ? for signatures and Get<T>. TypeOfName omits it because typeof(string?) does not compile.
// Parameter order: constructor parameters without a default, then required members, then constructor parameters
// with a default. Required members have no default, so they must come before optional parameters. Constructor
// arguments are still passed in constructor order, so construction is unaffected by this order.
// DefaultValue is the author's source text and is what the catalog records (unchanged). DefaultExpression is what
// the generated method declares. It is the source text when that is a literal or `default`. Otherwise it is the
// constant the compiler bound, so a default that names a constant only visible inside the Action still compiles in
// the state's scope.
// JsonSchema covers primitives, string, Guid, date/time and enums. Complex types (for example a Command) return null
// and are recorded by CLR type name only (v1).

// Parameters only, in method order. Used by the catalog generator.
// A primary constructor's declaring syntax is the type declaration that carries the parameter list. A record's
// copy constructor is implicitly declared and has one parameter of the record's own type, so it is excluded.
// Source text that binds the same way in any scope: a literal, `default`, `default(T)` of a predefined type, or a
// signed numeric literal.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed record ActionParameterModel
(
  string Type,
  string Name,
  string? DefaultValue,
  string TypeOfName,
  string? JsonSchema,
  string CatalogName,
  string? DefaultExpression,
  string? InitializerMember
);

internal sealed record ActionConstruction
(
  IMethodSymbol? ConstructorMethodSymbol,
  List<ActionParameterModel> Parameters,
  List<ITypeSymbol> ParameterTypes
);

internal static class ActionSetConstructorParser
{
  private const string SetsRequiredMembersAttribute = "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute";

  private static readonly SymbolDisplayFormat SignatureSymbolDisplayFormat = SymbolDisplayFormat.FullyQualifiedFormat
    .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

  public static ActionConstruction Parse(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    IMethodSymbol? methodSymbol = SelectConstructor(namedTypeSymbol, cancellationToken);
    List<(ActionParameterModel Model, ITypeSymbol Type)> constructorParameters = methodSymbol is null
      ? []
      : methodSymbol.Parameters.Select(parameterSymbol => (FromParameter(parameterSymbol, cancellationToken), parameterSymbol.Type)).ToList();

    bool setsRequiredMembers = methodSymbol?.GetAttributes()
      .Any(attributeData => attributeData.AttributeClass?.ToDisplayString() == SetsRequiredMembersAttribute) == true;
    List<(ActionParameterModel Model, ITypeSymbol Type)> requiredMembers = setsRequiredMembers ? [] : GetRequiredMembers(namedTypeSymbol);

    int firstOptional = constructorParameters.FindIndex(parameter => parameter.Model.DefaultValue is not null);
    if (firstOptional < 0) firstOptional = constructorParameters.Count;

    List<(ActionParameterModel Model, ITypeSymbol Type)> parameters = [];
    parameters.AddRange(constructorParameters.Take(firstOptional));
    parameters.AddRange(requiredMembers);
    parameters.AddRange(constructorParameters.Skip(firstOptional));
    return new ActionConstruction
    (
      methodSymbol,
      parameters.Select(parameter => parameter.Model).ToList(),
      parameters.Select(parameter => parameter.Type).ToList()
    );
  }

  public static List<ActionParameterModel> GetParameters(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken) =>
    Parse(namedTypeSymbol, cancellationToken).Parameters;

  private static IMethodSymbol? SelectConstructor(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    IMethodSymbol? methodSymbol = namedTypeSymbol.InstanceConstructors
      .FirstOrDefault(constructorMethodSymbol => IsPrimaryConstructor(constructorMethodSymbol, cancellationToken));
    bool explicitFirst = namedTypeSymbol is { TypeKind: TypeKind.Class, IsRecord: false };
    if (methodSymbol is not null && !explicitFirst)
      return methodSymbol;

    return FirstExplicitConstructor(namedTypeSymbol, cancellationToken) ?? methodSymbol;
  }

  private static IMethodSymbol? FirstExplicitConstructor(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    return namedTypeSymbol.InstanceConstructors
      .Where(constructorMethodSymbol => !constructorMethodSymbol.IsImplicitlyDeclared)
      .Select(constructorMethodSymbol => (Constructor: constructorMethodSymbol, Syntax: constructorMethodSymbol.DeclaringSyntaxReferences.FirstOrDefault()))
      .Where(candidate => candidate.Syntax?.GetSyntax(cancellationToken) is ConstructorDeclarationSyntax)
      .OrderBy(candidate => candidate.Syntax!.SyntaxTree.FilePath, StringComparer.Ordinal)
      .ThenBy(candidate => candidate.Syntax!.Span.Start)
      .Select(candidate => candidate.Constructor)
      .FirstOrDefault();
  }

  private static bool IsPrimaryConstructor(IMethodSymbol methodSymbol, CancellationToken cancellationToken)
  {
    foreach (SyntaxReference syntaxReference in methodSymbol.DeclaringSyntaxReferences)
    {
      if (syntaxReference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax { ParameterList: { } parameterListSyntax })
        continue;

      if (parameterListSyntax.Parameters.Count != methodSymbol.Parameters.Length)
        continue;

      bool isCopyConstructor = methodSymbol.IsImplicitlyDeclared
        && methodSymbol.Parameters.Length == 1
        && SymbolEqualityComparer.Default.Equals(methodSymbol.Parameters[0].Type, methodSymbol.ContainingType);
      if (!isCopyConstructor)
        return true;
    }

    return false;
  }

  private static ActionParameterModel FromParameter(IParameterSymbol parameterSymbol, CancellationToken cancellationToken)
  {
    ParameterSyntax? parameterSyntax = parameterSymbol.DeclaringSyntaxReferences
      .Select(syntaxReference => syntaxReference.GetSyntax(cancellationToken))
      .OfType<ParameterSyntax>()
      .FirstOrDefault();

    string fullTypeName = parameterSymbol.Type.ToDisplayString(SignatureSymbolDisplayFormat);
    string typeOfName = parameterSymbol.Type
      .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
      .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    ExpressionSyntax? expressionSyntax = parameterSyntax?.Default?.Value;
    string? defaultValue = expressionSyntax?.ToString();
    string? defaultExpression = expressionSyntax is null ? null : GetDefaultExpression(parameterSymbol, expressionSyntax);
    string name = parameterSyntax?.Identifier.Text ?? Escape(parameterSymbol.Name);

    return new ActionParameterModel
    (
      fullTypeName,
      name,
      defaultValue,
      typeOfName,
      GetJsonSchema(parameterSymbol.Type),
      parameterSymbol.Name,
      defaultExpression,
      InitializerMember: null
    );
  }

  private static List<(ActionParameterModel Model, ITypeSymbol Type)> GetRequiredMembers(INamedTypeSymbol namedTypeSymbol)
  {
    List<INamedTypeSymbol> chain = [];
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
      chain.Insert(0, currentNamedTypeSymbol);

    HashSet<string> seen = new(StringComparer.Ordinal);
    List<(ActionParameterModel Model, ITypeSymbol Type)> parameters = [];
    foreach (INamedTypeSymbol typeNamedTypeSymbol in chain)
    {
      foreach (ISymbol symbol in typeNamedTypeSymbol.GetMembers())
      {
        ITypeSymbol? typeSymbol = symbol switch
        {
          IPropertySymbol { IsRequired: true } propertySymbol => propertySymbol.Type,
          IFieldSymbol { IsRequired: true } fieldSymbol => fieldSymbol.Type,
          _ => null
        };
        if (typeSymbol is null || !seen.Add(symbol.Name)) continue;

        string catalogName = CamelCase(symbol.Name);
        parameters.Add
        ((
          new ActionParameterModel
          (
            typeSymbol.ToDisplayString(SignatureSymbolDisplayFormat),
            Escape(catalogName),
            DefaultValue: null,
            typeSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            GetJsonSchema(typeSymbol),
            catalogName,
            DefaultExpression: null,
            InitializerMember: Escape(symbol.Name)
          ),
          typeSymbol
        ));
      }
    }

    return parameters;
  }

  private static string? GetDefaultExpression(IParameterSymbol parameterSymbol, ExpressionSyntax expressionSyntax)
  {
    if (IsSelfContained(expressionSyntax) || !parameterSymbol.HasExplicitDefaultValue)
      return expressionSyntax.ToString();

    object? value = parameterSymbol.ExplicitDefaultValue;
    ITypeSymbol typeSymbol = parameterSymbol.Type;
    if (typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } namedTypeSymbol)
      typeSymbol = namedTypeSymbol.TypeArguments[0];

    if (value is null)
      return parameterSymbol.Type.IsValueType && parameterSymbol.Type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T
        ? "default"
        : "null";

    if (typeSymbol.TypeKind == TypeKind.Enum)
      return $"({typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false)})";

    switch (value)
    {
      case double number when double.IsNaN(number) || double.IsInfinity(number):
      case float single when float.IsNaN(single) || float.IsInfinity(single):
        return expressionSyntax.ToString();
    }

    string? literal = SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false);
    if (literal is null) return expressionSyntax.ToString();
    return value switch
    {
      float => literal + "F",
      double => literal + "D",
      decimal => literal + "M",
      long => literal + "L",
      ulong => literal + "UL",
      uint => literal + "U",
      _ => literal
    };
  }

  private static bool IsSelfContained(ExpressionSyntax expressionSyntax) => expressionSyntax switch
  {
    LiteralExpressionSyntax => true,
    DefaultExpressionSyntax { Type: PredefinedTypeSyntax } => true,
    PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax } => true,
    ParenthesizedExpressionSyntax parenthesizedExpressionSyntax => IsSelfContained(parenthesizedExpressionSyntax.Expression),
    _ => false
  };

  private static string CamelCase(string name) =>
    name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);

  internal static string Escape(string identifier) =>
    SyntaxFacts.GetKeywordKind(identifier) == SyntaxKind.None ? identifier : "@" + identifier;

  private static string? GetJsonSchema(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } namedTypeSymbol)
      typeSymbol = namedTypeSymbol.TypeArguments[0];

    if (typeSymbol.TypeKind == TypeKind.Enum)
    {
      IEnumerable<string> members = typeSymbol.GetMembers()
        .OfType<IFieldSymbol>()
        .Where(fieldSymbol => fieldSymbol.HasConstantValue)
        .Select(fieldSymbol => $"\"{fieldSymbol.Name}\"");
      return $"{{\"type\":\"string\",\"enum\":[{string.Join(",", members)}]}}";
    }

    switch (typeSymbol.SpecialType)
    {
      case SpecialType.System_Boolean:
        return "{\"type\":\"boolean\"}";
      case SpecialType.System_SByte:
      case SpecialType.System_Byte:
      case SpecialType.System_Int16:
      case SpecialType.System_UInt16:
      case SpecialType.System_Int32:
      case SpecialType.System_UInt32:
      case SpecialType.System_Int64:
      case SpecialType.System_UInt64:
        return "{\"type\":\"integer\"}";
      case SpecialType.System_Single:
      case SpecialType.System_Double:
      case SpecialType.System_Decimal:
        return "{\"type\":\"number\"}";
      case SpecialType.System_String:
      case SpecialType.System_Char:
        return "{\"type\":\"string\"}";
      case SpecialType.System_DateTime:
        return "{\"type\":\"string\",\"format\":\"date-time\"}";
    }

    return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) switch
    {
      "global::System.Guid" => "{\"type\":\"string\",\"format\":\"uuid\"}",
      "global::System.DateTimeOffset" => "{\"type\":\"string\",\"format\":\"date-time\"}",
      "global::System.DateOnly" => "{\"type\":\"string\",\"format\":\"date\"}",
      "global::System.TimeSpan" => "{\"type\":\"string\",\"format\":\"duration\"}",
      _ => null
    };
  }
}
