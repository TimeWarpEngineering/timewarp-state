#region Purpose
// Template reading, placeholder expansion and dotted-name resolution for DeclaredActionFacts (Mediator 043's rules).
#endregion

#region Design
// Mirrors TimeWarp.Mediator's request-pattern.templates.cs and request-pattern.type-names.cs. A
// dotted name resolves by trying each split between namespace and nested types, longest namespace first.
// When references duplicate a metadata name, only a single accessible candidate resolves the ambiguity.
// RuntimeName turns a dotted name into the runtime Type.FullName shape the manifest uses ('+' between nested types):
// the longest prefix that resolves to a type is that type's FullMetadataName, the rest is appended with '+'. A name
// with no resolvable prefix stays dotted.
// ResponseName is for the manifest only. It reads the response from the request interface text: the argument of
// TimeWarp.Mediator.IRequest<T>, or the IRequest<T> a non-generic interface extends. A void request (IRequest,
// IAction) and an interface it cannot resolve give null. Mediator, not State, decides whether the interface is valid.

// Namespace, containing types, and name, dotted. Null when any part is generic.
#endregion

namespace TimeWarp.State.Facts;

internal static partial class DeclaredActionFacts
{
  private const string RequestOfTMetadataName = "TimeWarp.Mediator.IRequest`1";

  internal static string? DottedName(INamedTypeSymbol namedTypeSymbol)
  {
    List<string> parts = [];
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (currentNamedTypeSymbol.Arity > 0 || currentNamedTypeSymbol.IsUnboundGenericType) return null;
      parts.Insert(0, currentNamedTypeSymbol.Name);
    }

    string typePart = string.Join(".", parts);
    return namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } namespaceSymbol
      ? namespaceSymbol.ToDisplayString() + "." + typePart
      : typePart;
  }

  internal static bool TryExpand(string template, string? host, string contract, string contractType, out string expanded)
  {
    System.Text.StringBuilder stringBuilder = new();
    expanded = string.Empty;
    int index = 0;
    while (index < template.Length)
    {
      char character = template[index];
      if (character == '}') return false;

      if (character != '{')
      {
        stringBuilder.Append(character);
        index++;
        continue;
      }

      int close = template.IndexOf('}', index + 1);
      if (close < 0) return false;

      switch (template.Substring(index + 1, close - index - 1))
      {
        case "Host":
          if (host is null) return false;
          stringBuilder.Append(host);
          break;
        case "Contract":
          stringBuilder.Append(contract);
          break;
        case "ContractType":
          stringBuilder.Append(contractType);
          break;
        default:
          return false;
      }

      index = close + 1;
    }

    expanded = stringBuilder.ToString();
    return true;
  }

  private static bool TryReadTemplate(AttributeData attributeData, string parameterName, string fieldName, out string value)
  {
    value = string.Empty;
    if (attributeData.AttributeConstructor is { } methodSymbol)
    {
      ImmutableArray<IParameterSymbol> parameters = methodSymbol.Parameters;
      ImmutableArray<TypedConstant> arguments = attributeData.ConstructorArguments;
      for (int index = 0; index < Math.Min(parameters.Length, arguments.Length); index++)
      {
        if (!string.Equals(parameters[index].Name, parameterName, StringComparison.Ordinal)) continue;

        TypedConstant typedConstant = arguments[index];
        if (typedConstant.Kind != TypedConstantKind.Primitive || typedConstant.Value is not string text || text.Trim().Length == 0) return false;

        value = text;
        return true;
      }
    }

    for (INamedTypeSymbol? namedTypeSymbol = attributeData.AttributeClass; namedTypeSymbol is not null; namedTypeSymbol = namedTypeSymbol.BaseType)
    {
      foreach (ISymbol symbol in namedTypeSymbol.GetMembers(fieldName))
      {
        if (symbol is IFieldSymbol { IsConst: true, ConstantValue: string text } && text.Trim().Length > 0)
        {
          value = text;
          return true;
        }
      }
    }

    return false;
  }

  private static bool TryReadContracts(AttributeData attributeData, out ImmutableArray<TypedConstant> contracts)
  {
    contracts = ImmutableArray<TypedConstant>.Empty;
    if (attributeData.AttributeConstructor is not { } methodSymbol) return false;

    ImmutableArray<IParameterSymbol> parameters = methodSymbol.Parameters;
    ImmutableArray<TypedConstant> arguments = attributeData.ConstructorArguments;
    for (int index = 0; index < Math.Min(parameters.Length, arguments.Length); index++)
    {
      if (!string.Equals(parameters[index].Name, "contracts", StringComparison.Ordinal)) continue;

      TypedConstant typedConstant = arguments[index];
      if (typedConstant.Kind != TypedConstantKind.Array || typedConstant.IsNull) return false;

      contracts = typedConstant.Values;
      return true;
    }

    return false;
  }

  internal static bool IsDottedTypeName(string name)
  {
    string stripped = StripGlobal(name);
    return stripped.Length > 0 && stripped.Split('.').All(SyntaxFacts.IsValidIdentifier);
  }

  internal static string StripGlobal(string name)
  {
    string trimmed = name.Trim();
    return trimmed.StartsWith("global::", StringComparison.Ordinal) ? trimmed.Substring("global::".Length) : trimmed;
  }

  public static INamedTypeSymbol? ResolveDotted(Compilation compilation, string dottedName)
  {
    string name = StripGlobal(dottedName);
    if (name.Length == 0) return null;

    string[] segments = name.Split('.');
    for (int split = segments.Length - 1; split >= 0; split--)
    {
      string namespacePart = string.Join(".", segments, 0, split);
      string typePart = string.Join("+", segments, split, segments.Length - split);
      string metadataName = namespacePart.Length == 0 ? typePart : namespacePart + "." + typePart;
      if (ByMetadataName(compilation, metadataName) is { } namedTypeSymbol) return namedTypeSymbol;
    }

    return null;
  }

  private static INamedTypeSymbol? ByMetadataName(Compilation compilation, string metadataName)
  {
    if (compilation.GetTypeByMetadataName(metadataName) is { } namedTypeSymbol) return namedTypeSymbol;

    INamedTypeSymbol? accessibleNamedTypeSymbol = null;
    foreach (INamedTypeSymbol candidateNamedTypeSymbol in compilation.GetTypesByMetadataName(metadataName))
    {
      if (!compilation.IsSymbolAccessibleWithin(candidateNamedTypeSymbol, compilation.Assembly)) continue;
      if (accessibleNamedTypeSymbol is not null) return null;
      accessibleNamedTypeSymbol = candidateNamedTypeSymbol;
    }

    return accessibleNamedTypeSymbol;
  }

  public static string RuntimeName(Compilation compilation, string dottedName)
  {
    string[] segments = StripGlobal(dottedName).Split('.');
    for (int length = segments.Length; length > 0; length--)
    {
      if (ResolveDotted(compilation, string.Join(".", segments, 0, length)) is not { } namedTypeSymbol) continue;

      string rest = string.Join("+", segments, length, segments.Length - length);
      string head = StateSymbolFacts.FullMetadataName(namedTypeSymbol);
      return rest.Length == 0 ? head : head + "+" + rest;
    }

    return string.Join(".", segments);
  }

  public static string? ResponseName(Compilation compilation, string requestInterfaceName)
  {
    TypeSyntax typeSyntax = SyntaxFactory.ParseTypeName(requestInterfaceName);
    if (typeSyntax.ContainsDiagnostics) return null;
    if (typeSyntax is AliasQualifiedNameSyntax { Alias.Identifier.ValueText: "global" } aliasQualifiedNameSyntax) typeSyntax = aliasQualifiedNameSyntax.Name;

    (string? left, SimpleNameSyntax? simpleNameSyntax) = typeSyntax switch
    {
      QualifiedNameSyntax qualifiedNameSyntax => (qualifiedNameSyntax.Left.ToString(), qualifiedNameSyntax.Right),
      SimpleNameSyntax simpleSimpleNameSyntax => (null, simpleSimpleNameSyntax),
      _ => (null, null)
    };
    if (simpleNameSyntax is null) return null;

    if (simpleNameSyntax is GenericNameSyntax genericNameSyntax)
    {
      string definitionName = (left is null ? "" : left + ".") + genericNameSyntax.Identifier.ValueText + "`" + genericNameSyntax.Arity;
      INamedTypeSymbol? namedTypeSymbol = ResolveDotted(compilation, definitionName);
      if (namedTypeSymbol is null || genericNameSyntax.Arity != 1) return null;
      return StateSymbolFacts.FullMetadataName(namedTypeSymbol) == RequestOfTMetadataName
        ? StripGlobal(genericNameSyntax.TypeArgumentList.Arguments[0].ToString())
        : null;
    }

    INamedTypeSymbol? requestInterfaceNamedTypeSymbol = ResolveDotted(compilation, (left is null ? "" : left + ".") + simpleNameSyntax.Identifier.ValueText);
    INamedTypeSymbol? requestOfTNamedTypeSymbol = ByMetadataName(compilation, RequestOfTMetadataName);
    if (requestInterfaceNamedTypeSymbol is null || requestOfTNamedTypeSymbol is null) return null;

    INamedTypeSymbol? responseNamedTypeSymbol = requestInterfaceNamedTypeSymbol.AllInterfaces
      .FirstOrDefault(candidateNamedTypeSymbol => SymbolEqualityComparer.Default.Equals(candidateNamedTypeSymbol.OriginalDefinition, requestOfTNamedTypeSymbol));
    return responseNamedTypeSymbol?.TypeArguments[0].ToDisplayString();
  }
}
