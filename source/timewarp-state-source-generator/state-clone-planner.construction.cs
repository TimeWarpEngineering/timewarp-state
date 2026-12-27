#region Purpose
// Chooses the constructor a generated clone calls.
#endregion

#region Design
// A collection subclass prefers a comparer constructor, then the ordinary path. The ordinary path prefers a parameterless constructor, then the accessible constructor with the fewest parameters, then any constructor through an UnsafeAccessor. Required members are initialized to default unless SetsRequiredMembers is present.

// A subclass does not inherit the base collection constructors. When it declares one that accepts the comparer,
// pass source.Comparer. Pass source.Count only for an int whose name contains "capacity". A constructor whose
// int means something else (maxEntries, version) is skipped, so a comparer-only constructor wins. Otherwise the
// ordinary constructor path runs, which is what a subclass with only the implicit parameterless constructor can call.
// ConcurrentDictionary has no count-and-comparer constructor. Any other int is not a capacity.
// BCL collection constructors name this parameter capacity. initialCapacity counts. maxEntries and version do not.
// Parameterless constructor first (any accessibility, as the reflection cloner did), else the accessible
// constructor with the fewest parameters, else any constructor through UnsafeAccessor. Arguments are typed
// defaults (or the declared default value) so overloads of the same arity stay unambiguous. A constructor that
// rejects default arguments throws at run time; implement ICloneable on that type.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private bool TryEmitSubclassConstruction(INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, List<string> lines, out string? problem)
  {
    if (TryEmitComparerConstruction(namedTypeSymbol, collectionKind, lines, out problem))
    {
      return true;
    }

    if (problem is not null)
    {
      return false;
    }

    return TryEmitConstruction(namedTypeSymbol, lines, out problem);
  }

  private bool TryEmitComparerConstruction(INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, List<string> lines, out string? problem)
  {
    problem = null;
    if (!HasSourceComparer(collectionKind))
    {
      return false;
    }

    ITypeSymbol? typeSymbol = ComparerPropertyType(namedTypeSymbol);
    if (typeSymbol is null)
    {
      return false;
    }

    IMethodSymbol? methodSymbol = null;
    int chosenScore = int.MinValue;
    foreach (IMethodSymbol constructorMethodSymbol in namedTypeSymbol.InstanceConstructors)
    {
      if (!IsComparerConstructor(constructorMethodSymbol, typeSymbol, collectionKind))
      {
        continue;
      }

      int score = (IsAccessible(constructorMethodSymbol) ? 100 : 0)
        + constructorMethodSymbol.Parameters.Count(IsCapacityParameter) * 10
        - constructorMethodSymbol.Parameters.Length;
      if (score > chosenScore)
      {
        methodSymbol = constructorMethodSymbol;
        chosenScore = score;
      }
    }

    if (methodSymbol is null)
    {
      return false;
    }

    List<string> arguments = [];
    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      arguments.Add(IsCapacityParameter(parameterSymbol) ? "source.Count" : "source.Comparer");
    }

    return EmitConstructedClone(namedTypeSymbol, methodSymbol, arguments, lines, out problem);
  }

  private bool IsComparerConstructor(IMethodSymbol methodSymbol, ITypeSymbol typeSymbol, CollectionKind collectionKind)
  {
    if (methodSymbol.Parameters.Length == 0
        || methodSymbol.Parameters.Any(parameterSymbol => parameterSymbol.RefKind != RefKind.None))
    {
      return false;
    }

    int ints = 0;
    bool sawComparer = false;
    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      if (parameterSymbol.Type.SpecialType == SpecialType.System_Int32)
      {
        if (collectionKind == CollectionKind.ConcurrentDictionary || !IsCapacityParameter(parameterSymbol))
        {
          return false;
        }

        ints++;
        if (ints > 1)
        {
          return false;
        }

        continue;
      }

      if (IsComparer(parameterSymbol.Type) && Compilation.HasImplicitConversion(typeSymbol, parameterSymbol.Type))
      {
        sawComparer = true;
        continue;
      }

      return false;
    }

    return sawComparer;
  }

  private static bool IsCapacityParameter(IParameterSymbol parameterSymbol) =>
    parameterSymbol.Type.SpecialType == SpecialType.System_Int32
    && parameterSymbol.Name.Contains("capacity", StringComparison.OrdinalIgnoreCase);

  private static bool HasSourceComparer(CollectionKind collectionKind) =>
    collectionKind is CollectionKind.Dictionary
      or CollectionKind.HashSet
      or CollectionKind.SortedSet
      or CollectionKind.SortedDictionary
      or CollectionKind.SortedList
      or CollectionKind.ConcurrentDictionary;

  private static ITypeSymbol? ComparerPropertyType(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers("Comparer").OfType<IPropertySymbol>())
      {
        if (propertySymbol.GetMethod is not null && propertySymbol.Parameters.Length == 0 && !propertySymbol.IsStatic)
        {
          return propertySymbol.Type;
        }
      }
    }

    return null;
  }

  private bool EmitConstructedClone(
    INamedTypeSymbol namedTypeSymbol,
    IMethodSymbol methodSymbol,
    IReadOnlyList<string> arguments,
    List<string> lines,
    out string? problem)
  {
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    string argumentList = string.Join(", ", arguments);
    if (IsAccessible(methodSymbol))
    {
      List<string>? required = RequiredInitializer(namedTypeSymbol, methodSymbol);
      if (required is null)
      {
        problem = null;
        return false;
      }

      if (required.Count == 0)
      {
        lines.Add($"{name} clone = new({argumentList});");
      }
      else
      {
        lines.Add($"{name} clone = new({argumentList})");
        lines.Add("{");
        foreach (string member in required)
        {
          lines.Add($"  {member} = default!,");
        }

        lines.Add("};");
      }

      problem = null;
      return true;
    }

    string? call = ConstructorAccessor(namedTypeSymbol, methodSymbol, out problem);
    if (call is null)
    {
      return false;
    }

    lines.Add($"{name} clone = {call}({argumentList});");
    return true;
  }

  private bool TryEmitConstruction(INamedTypeSymbol namedTypeSymbol, List<string> lines, out string? problem)
  {
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    List<IMethodSymbol> candidates = namedTypeSymbol.InstanceConstructors
      .Where(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length != 1
        || !SymbolEqualityComparer.Default.Equals(constructorMethodSymbol.Parameters[0].Type, namedTypeSymbol))
      .Where(constructorMethodSymbol => constructorMethodSymbol.Parameters.All(parameterSymbol => parameterSymbol.RefKind == RefKind.None && CanNameDeep(parameterSymbol.Type)))
      .ToList();
    IMethodSymbol? methodSymbol = candidates.FirstOrDefault(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length == 0);
    IMethodSymbol? accessibleMethodSymbol = methodSymbol is not null && IsAccessible(methodSymbol)
      ? methodSymbol
      : methodSymbol is null
        ? candidates.Where(IsAccessible).OrderBy(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length).FirstOrDefault()
        : null;

    if (accessibleMethodSymbol is not null)
    {
      List<string>? required = RequiredInitializer(namedTypeSymbol, accessibleMethodSymbol);
      if (required is not null)
      {
        string arguments = string.Join(", ", accessibleMethodSymbol.Parameters.Select(ArgumentFor));
        if (required.Count == 0)
        {
          lines.Add($"{name} clone = new({arguments});");
        }
        else
        {
          lines.Add($"{name} clone = new({arguments})");
          lines.Add("{");
          foreach (string member in required)
          {
            lines.Add($"  {member} = default!,");
          }

          lines.Add("};");
        }

        problem = null;
        return true;
      }
    }

    IMethodSymbol? anyMethodSymbol = methodSymbol ?? accessibleMethodSymbol ?? candidates.OrderBy(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length).FirstOrDefault();
    if (anyMethodSymbol is null)
    {
      problem = "it has no constructor the generated clone can call";
      return false;
    }

    string? call = ConstructorAccessor(namedTypeSymbol, anyMethodSymbol, out problem);
    if (call is null)
    {
      return false;
    }

    lines.Add($"{name} clone = {call}({string.Join(", ", anyMethodSymbol.Parameters.Select(ArgumentFor))});");
    return true;
  }

  private static string ArgumentFor(IParameterSymbol parameterSymbol)
  {
    string typeName = parameterSymbol.Type.ToDisplayString(FormatSymbolDisplayFormat);
    if (parameterSymbol.HasExplicitDefaultValue
        && parameterSymbol.ExplicitDefaultValue is { } value
        && IsFinite(value)
        && SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false) is { Length: > 0 } literal)
    {
      return $"({typeName})({literal})";
    }

    return parameterSymbol.Type.IsValueType ? $"default({typeName})" : $"default({typeName})!";
  }

  private static bool IsFinite(object value) =>
    value switch
    {
      double number => !double.IsNaN(number) && !double.IsInfinity(number),
      float number => !float.IsNaN(number) && !float.IsInfinity(number),
      _ => true
    };

  private List<string>? RequiredInitializer(INamedTypeSymbol namedTypeSymbol, IMethodSymbol methodSymbol)
  {
    if (methodSymbol.GetAttributes().Any(attributeData => attributeData.AttributeClass?.Name == "SetsRequiredMembersAttribute"))
    {
      return [];
    }

    List<string> names = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (INamedTypeSymbol currentNamedTypeSymbol in EnumerateHierarchy(namedTypeSymbol, null))
    {
      foreach (ISymbol symbol in currentNamedTypeSymbol.GetMembers())
      {
        switch (symbol)
        {
          case IPropertySymbol { IsRequired: true } propertySymbol when seen.Add(propertySymbol.Name):
            if (propertySymbol.SetMethod is null)
            {
              return null;
            }

            names.Add(propertySymbol.Name);
            break;
          case IFieldSymbol { IsRequired: true } fieldSymbol when seen.Add(fieldSymbol.Name):
            if (fieldSymbol.IsReadOnly)
            {
              return null;
            }

            names.Add(fieldSymbol.Name);
            break;
        }
      }
    }

    return names;
  }

  private bool IsAccessible(ISymbol symbol)
  {
    return symbol.DeclaredAccessibility switch
    {
      Accessibility.Public => true,
      Accessibility.Internal or Accessibility.ProtectedOrInternal =>
        SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, Compilation.Assembly),
      _ => false
    };
  }

}
