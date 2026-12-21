#region Purpose
// Emits one UnsafeAccessor holder class per declaring type definition.
#endregion

#region Design
// A generic declaring type gets a generic holder whose type parameters mirror the definition, which is the .NET 9 generic UnsafeAccessor rule. Field and constructor accessors are reused by name inside the holder.

// Writes a type with the holder's type parameter names. Nullable reference annotations are dropped: the runtime
// matches the field signature, which has none.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private string? FieldAccessor(INamedTypeSymbol namedTypeSymbol, string fieldName, ITypeSymbol typeSymbol, out string? problem)
  {
    Holder? holder = GetHolder(namedTypeSymbol.OriginalDefinition, out problem);
    if (holder is null)
    {
      return null;
    }

    if (!CanNameDeep(typeSymbol))
    {
      problem = $"its type '{typeSymbol.ToDisplayString()}' is not accessible to generated code";
      return null;
    }

    if (!holder.Methods.TryGetValue("field:" + fieldName, out string? method))
    {
      method = $"F_{Sanitize(DisplayMemberName(fieldName))}_{StableHash(fieldName)}";
      holder.Methods.Add("field:" + fieldName, method);
      string literal = fieldName.Replace("\\", "\\\\").Replace("\"", "\\\"");
      string reference = holder.NamedTypeSymbol.IsReferenceType ? string.Empty : "ref ";
      holder.Members.Add(
        $"[{UnsafeAccessor}({UnsafeAccessorKind}.Field, Name = \"{literal}\")] " +
        $"internal static extern ref {TypeText(typeSymbol, holder.Map)} {method}({reference}{holder.Self} target);");
    }

    return holder.Name + HolderArguments(namedTypeSymbol) + "." + method;
  }

  private string? ConstructorAccessor(INamedTypeSymbol namedTypeSymbol, IMethodSymbol methodSymbol, out string? problem)
  {
    Holder? holder = GetHolder(namedTypeSymbol.OriginalDefinition, out problem);
    if (holder is null)
    {
      return null;
    }

    IMethodSymbol definitionMethodSymbol = methodSymbol.OriginalDefinition;
    string parameters = string.Join(", ", definitionMethodSymbol.Parameters.Select((parameterSymbol, index) => $"{TypeText(parameterSymbol.Type, holder.Map)} p{index}"));
    string key = "ctor:" + parameters;
    if (!holder.Methods.TryGetValue(key, out string? method))
    {
      method = $"New_{StableHash(key)}";
      holder.Methods.Add(key, method);
      holder.Members.Add(
        $"[{UnsafeAccessor}({UnsafeAccessorKind}.Constructor)] internal static extern {holder.Self} {method}({parameters});");
    }

    return holder.Name + HolderArguments(namedTypeSymbol) + "." + method;
  }

  private Holder? GetHolder(INamedTypeSymbol namedTypeSymbol, out string? problem)
  {
    if (Holders.TryGetValue(namedTypeSymbol, out Holder? existingHolder))
    {
      problem = existingHolder.Problem;
      return existingHolder.Problem is null ? existingHolder : null;
    }

    List<ITypeParameterSymbol> parameters = AllTypeParameters(namedTypeSymbol);
    Dictionary<ITypeParameterSymbol, string> map = new(SymbolEqualityComparer.Default);
    for (int index = 0; index < parameters.Count; index++)
    {
      map[parameters[index]] = $"T{index}";
    }

    Holder holder = new()
    {
      NamedTypeSymbol = namedTypeSymbol,
      Map = map,
      Name = UniqueName("Access_" + Sanitize(namedTypeSymbol.ToDisplayString()), "holder:" + namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat)),
      TypeParameters = parameters.Count == 0 ? string.Empty : "<" + string.Join(", ", parameters.Select(typeParameterSymbol => map[typeParameterSymbol])) + ">",
      Self = TypeText(namedTypeSymbol, map)
    };

    if (!CanName(namedTypeSymbol))
    {
      holder.Problem = $"'{namedTypeSymbol.ToDisplayString()}' is not accessible to generated code";
    }

    foreach (ITypeParameterSymbol typeParameterSymbol in parameters)
    {
      if (typeParameterSymbol.ConstraintTypes.Any(constraintTypeSymbol => !CanNameDeep(constraintTypeSymbol)))
      {
        holder.Problem = $"a constraint on '{namedTypeSymbol.ToDisplayString()}' is not accessible to generated code";
      }

      string? clause = ConstraintClause(typeParameterSymbol, map);
      if (clause is not null)
      {
        holder.Constraints.Add(clause);
      }
    }

    Holders.Add(namedTypeSymbol, holder);
    problem = holder.Problem;
    return holder.Problem is null ? holder : null;
  }

  private static string? ConstraintClause(ITypeParameterSymbol typeParameterSymbol, Dictionary<ITypeParameterSymbol, string> map)
  {
    List<string> parts = [];
    if (typeParameterSymbol.HasReferenceTypeConstraint)
    {
      parts.Add("class");
    }
    else if (typeParameterSymbol.HasUnmanagedTypeConstraint)
    {
      parts.Add("unmanaged");
    }
    else if (typeParameterSymbol.HasValueTypeConstraint)
    {
      parts.Add("struct");
    }
    else if (typeParameterSymbol.HasNotNullConstraint)
    {
      parts.Add("notnull");
    }

    parts.AddRange(typeParameterSymbol.ConstraintTypes.Select(constraintTypeSymbol => TypeText(constraintTypeSymbol, map)));
    if (typeParameterSymbol.HasConstructorConstraint && !typeParameterSymbol.HasValueTypeConstraint)
    {
      parts.Add("new()");
    }

    if (typeParameterSymbol.AllowsRefLikeType)
    {
      parts.Add("allows ref struct");
    }

    return parts.Count == 0 ? null : $"where {map[typeParameterSymbol]} : {string.Join(", ", parts)}";
  }

  private static List<ITypeParameterSymbol> AllTypeParameters(INamedTypeSymbol namedTypeSymbol)
  {
    List<ITypeParameterSymbol> parameters = namedTypeSymbol.ContainingType is { } containingNamedTypeSymbol ? AllTypeParameters(containingNamedTypeSymbol) : [];
    parameters.AddRange(namedTypeSymbol.TypeParameters);
    return parameters;
  }

  private static List<ITypeSymbol> AllTypeArguments(INamedTypeSymbol namedTypeSymbol)
  {
    List<ITypeSymbol> arguments = namedTypeSymbol.ContainingType is { } containingNamedTypeSymbol ? AllTypeArguments(containingNamedTypeSymbol) : [];
    arguments.AddRange(namedTypeSymbol.TypeArguments);
    return arguments;
  }

  private static string HolderArguments(INamedTypeSymbol namedTypeSymbol)
  {
    List<ITypeSymbol> arguments = AllTypeArguments(namedTypeSymbol);
    return arguments.Count == 0 ? string.Empty : "<" + string.Join(", ", arguments.Select(argumentTypeSymbol => argumentTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat))) + ">";
  }

  private static string TypeText(ITypeSymbol typeSymbol, Dictionary<ITypeParameterSymbol, string> map)
  {
    switch (typeSymbol)
    {
      case ITypeParameterSymbol typeParameterSymbol:
        return map.TryGetValue(typeParameterSymbol, out string? name) ? name : typeParameterSymbol.Name;
      case IArrayTypeSymbol arrayTypeSymbol:
        StringBuilder stringBuilder = new();
        ITypeSymbol elementTypeSymbol = arrayTypeSymbol;
        while (elementTypeSymbol is IArrayTypeSymbol currentArrayTypeSymbol)
        {
          stringBuilder.Append('[').Append(new string(',', currentArrayTypeSymbol.Rank - 1)).Append(']');
          elementTypeSymbol = currentArrayTypeSymbol.ElementType;
        }

        return TypeText(elementTypeSymbol, map) + stringBuilder;
      case IPointerTypeSymbol pointerTypeSymbol:
        return TypeText(pointerTypeSymbol.PointedAtType, map) + "*";
      case INamedTypeSymbol namedTypeSymbol:
        if (namedTypeSymbol.IsTupleType && namedTypeSymbol.TupleUnderlyingType is { } underlyingNamedTypeSymbol)
        {
          namedTypeSymbol = underlyingNamedTypeSymbol;
        }

        string prefix = namedTypeSymbol.ContainingType is { } containingTypeNamedTypeSymbol
          ? TypeText(containingTypeNamedTypeSymbol, map) + "."
          : namedTypeSymbol.ContainingNamespace is null || namedTypeSymbol.ContainingNamespace.IsGlobalNamespace
            ? "global::"
            : "global::" + namedTypeSymbol.ContainingNamespace.ToDisplayString() + ".";
        string identifier = SyntaxFacts.GetKeywordKind(namedTypeSymbol.Name) == SyntaxKind.None ? namedTypeSymbol.Name : "@" + namedTypeSymbol.Name;
        string arguments = namedTypeSymbol.TypeArguments.Length == 0
          ? string.Empty
          : "<" + string.Join(", ", namedTypeSymbol.TypeArguments.Select(argumentTypeSymbol => TypeText(argumentTypeSymbol, map))) + ">";
        return prefix + identifier + arguments;
      default:
        return typeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    }
  }

}
