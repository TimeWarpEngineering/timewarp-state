#region Purpose
// Finds concrete subtypes a runtime-type dispatch can name.
#endregion

#region Design
// Closed non-generic targets cache both implementation and derived lists. A generic target is closed per construction, so it is not cached. Candidate assemblies that reference the declaring assembly are cached so each scan walks ReferencedAssemblySymbols once.

// Concrete known types (classes and structs) that implement an interface or derive from an abstract class.
// A known subtype the generated switch cannot name or close would reach the runtime throw, so it fails the build
// instead, unless it implements ICloneable (the dispatch's ICloneable case clones it).
// Concrete subtypes of target among the candidate types. A generic definition whose base chain or interfaces reach
// target's definition (GD<T> : GB<T> for GB<int>) is closed over target's type arguments (GD<int>) when they
// determine every type parameter and satisfy the constraints; otherwise the definition itself is returned, which
// CanCase rejects, so it is TWSG002.
// For a generic definition that can reach target, the construction that is a target subtype, or the definition
// itself when its type parameters are not determined by target or its constraints do not hold. Null when no
// construction of type can be a target.
// The supertypes of a generic definition (base chain, plus interfaces for an interface target) that share target's
// definition, still written in the definition's own type parameters (GB<T> for GD<T> : GB<T>).
// Binds owner's type parameters so that pattern equals actual. False when the shapes cannot match, which means no
// construction of owner is ever a target (X<T> : GB<List<T>> for GB<int>).
// Constructs a top-level generic definition when every type parameter is bound to a closed type that meets its
// constraints; null otherwise.
// The constraint types of parameter with the constructed type's arguments substituted for the definition's type
// parameters (IComparable<T> becomes IComparable<int>). A shape Substitute does not rewrite keeps its type parameters,
// so the conversion check fails and the subtype stays TWSG002.
// Source types, plus, for a target declared in a non-framework referenced assembly, the types of that assembly and of
// the non-framework referenced assemblies that reference it (a contracts project and its siblings). A subtype in an
// assembly this compilation does not reference cannot be seen, and stays a runtime throw.
// Framework assemblies (the BCL and Microsoft.* packages): too large to scan for subtypes, and a ProduceReferenceAssembly
// hint is not actionable for them.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private List<INamedTypeSymbol> FindImplementations(INamedTypeSymbol namedTypeSymbol) => FindSubtypes(namedTypeSymbol, implementations: true);

  private List<INamedTypeSymbol> FindDerived(INamedTypeSymbol namedTypeSymbol) => FindSubtypes(namedTypeSymbol, implementations: false);

  private List<INamedTypeSymbol> FindSubtypes(INamedTypeSymbol namedTypeSymbol, bool implementations)
  {
    if (namedTypeSymbol.IsGenericType)
    {
      return OrderSubtypes(namedTypeSymbol, implementations);
    }

    if (!ClosedSubtypeCache.TryGetValue(namedTypeSymbol, out (List<INamedTypeSymbol> Implementations, List<INamedTypeSymbol> Derived) pair))
    {
      pair = (
        OrderSubtypes(namedTypeSymbol, implementations: true),
        OrderSubtypes(namedTypeSymbol, implementations: false));
      ClosedSubtypeCache.Add(namedTypeSymbol, pair);
    }

    return implementations ? pair.Implementations : pair.Derived;
  }

  private List<INamedTypeSymbol> OrderSubtypes(INamedTypeSymbol namedTypeSymbol, bool implementations) =>
    Subtypes(namedTypeSymbol, implementations)
      .Where(CanCase)
      .OrderByDescending(Depth)
      .ToList();

  private INamedTypeSymbol? FindHiddenSubtype(INamedTypeSymbol namedTypeSymbol, bool implementations) =>
    Subtypes(namedTypeSymbol, implementations)
      .FirstOrDefault(namedTypeSymbol => !CanCase(namedTypeSymbol) && !ImplementsICloneable(namedTypeSymbol));

  private IEnumerable<INamedTypeSymbol> Subtypes(INamedTypeSymbol namedTypeSymbol, bool implementations)
  {
    foreach (INamedTypeSymbol typeNamedTypeSymbol in CandidateTypes(namedTypeSymbol))
    {
      if (IsConcreteSubtype(typeNamedTypeSymbol, namedTypeSymbol, implementations))
      {
        yield return typeNamedTypeSymbol;
        continue;
      }

      if (CloseOver(typeNamedTypeSymbol, namedTypeSymbol, implementations) is { } closedNamedTypeSymbol)
      {
        yield return closedNamedTypeSymbol;
      }
    }
  }

  private INamedTypeSymbol? CloseOver(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol targetNamedTypeSymbol, bool implementations)
  {
    if (!namedTypeSymbol.IsGenericType || !namedTypeSymbol.IsDefinition || !targetNamedTypeSymbol.IsGenericType || namedTypeSymbol.IsAbstract
        || SymbolEqualityComparer.Default.Equals(namedTypeSymbol, targetNamedTypeSymbol.OriginalDefinition)
        || (implementations ? namedTypeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct) : namedTypeSymbol.TypeKind != TypeKind.Class))
    {
      return null;
    }

    INamedTypeSymbol? resultNamedTypeSymbol = null;
    foreach (INamedTypeSymbol viewNamedTypeSymbol in SupertypeViews(namedTypeSymbol, targetNamedTypeSymbol.OriginalDefinition, implementations))
    {
      Dictionary<ITypeParameterSymbol, ITypeSymbol> map = new(SymbolEqualityComparer.Default);
      if (!Unify(viewNamedTypeSymbol, targetNamedTypeSymbol, namedTypeSymbol, map))
      {
        continue;
      }

      if (TryConstruct(namedTypeSymbol, map) is { } closedNamedTypeSymbol && IsConcreteSubtype(closedNamedTypeSymbol, targetNamedTypeSymbol, implementations))
      {
        return closedNamedTypeSymbol;
      }

      resultNamedTypeSymbol = namedTypeSymbol;
    }

    return resultNamedTypeSymbol;
  }

  private static IEnumerable<INamedTypeSymbol> SupertypeViews(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol targetDefinitionNamedTypeSymbol, bool implementations)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol.OriginalDefinition, targetDefinitionNamedTypeSymbol))
      {
        yield return currentNamedTypeSymbol;
      }
    }

    if (!implementations || targetDefinitionNamedTypeSymbol.TypeKind != TypeKind.Interface)
    {
      yield break;
    }

    foreach (INamedTypeSymbol implementedNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (SymbolEqualityComparer.Default.Equals(implementedNamedTypeSymbol.OriginalDefinition, targetDefinitionNamedTypeSymbol))
      {
        yield return implementedNamedTypeSymbol;
      }
    }
  }

  private static bool Unify(ITypeSymbol typeSymbol, ITypeSymbol actualTypeSymbol, INamedTypeSymbol namedTypeSymbol, Dictionary<ITypeParameterSymbol, ITypeSymbol> map)
  {
    if (typeSymbol is ITypeParameterSymbol typeParameterSymbol && SymbolEqualityComparer.Default.Equals(typeParameterSymbol.ContainingSymbol, namedTypeSymbol))
    {
      if (map.TryGetValue(typeParameterSymbol, out ITypeSymbol? boundTypeSymbol))
      {
        return SymbolEqualityComparer.Default.Equals(boundTypeSymbol, actualTypeSymbol);
      }

      map.Add(typeParameterSymbol, actualTypeSymbol);
      return true;
    }

    switch (typeSymbol)
    {
      case IArrayTypeSymbol arrayTypeSymbol when actualTypeSymbol is IArrayTypeSymbol actualArrayArrayTypeSymbol:
        return arrayTypeSymbol.Rank == actualArrayArrayTypeSymbol.Rank && Unify(arrayTypeSymbol.ElementType, actualArrayArrayTypeSymbol.ElementType, namedTypeSymbol, map);
      case INamedTypeSymbol patternNamedNamedTypeSymbol when patternNamedNamedTypeSymbol.IsGenericType && actualTypeSymbol is INamedTypeSymbol actualNamedNamedTypeSymbol:
        if (!SymbolEqualityComparer.Default.Equals(patternNamedNamedTypeSymbol.OriginalDefinition, actualNamedNamedTypeSymbol.OriginalDefinition))
        {
          return false;
        }

        List<ITypeSymbol> patternArguments = AllTypeArguments(patternNamedNamedTypeSymbol);
        List<ITypeSymbol> actualArguments = AllTypeArguments(actualNamedNamedTypeSymbol);
        if (patternArguments.Count != actualArguments.Count)
        {
          return false;
        }

        for (int index = 0; index < patternArguments.Count; index++)
        {
          if (!Unify(patternArguments[index], actualArguments[index], namedTypeSymbol, map))
          {
            return false;
          }
        }

        return true;
      default:
        return SymbolEqualityComparer.Default.Equals(typeSymbol, actualTypeSymbol);
    }
  }

  private INamedTypeSymbol? TryConstruct(INamedTypeSymbol namedTypeSymbol, Dictionary<ITypeParameterSymbol, ITypeSymbol> map)
  {
    if (namedTypeSymbol.ContainingType is { IsGenericType: true })
    {
      return null;
    }

    ITypeSymbol[] arguments = new ITypeSymbol[namedTypeSymbol.TypeParameters.Length];
    for (int index = 0; index < arguments.Length; index++)
    {
      if (!map.TryGetValue(namedTypeSymbol.TypeParameters[index], out ITypeSymbol? typeSymbol) || ContainsTypeParameter(typeSymbol))
      {
        return null;
      }

      arguments[index] = typeSymbol;
    }

    INamedTypeSymbol constructedNamedTypeSymbol = namedTypeSymbol.Construct(arguments);
    for (int index = 0; index < arguments.Length; index++)
    {
      if (!SatisfiesConstraints(namedTypeSymbol.TypeParameters[index], arguments[index], constructedNamedTypeSymbol))
      {
        return null;
      }
    }

    return constructedNamedTypeSymbol;
  }

  private bool SatisfiesConstraints(ITypeParameterSymbol typeParameterSymbol, ITypeSymbol typeSymbol, INamedTypeSymbol namedTypeSymbol)
  {
    bool nullableValue = typeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
    if (typeParameterSymbol.HasReferenceTypeConstraint && !typeSymbol.IsReferenceType)
    {
      return false;
    }

    if (typeParameterSymbol.HasValueTypeConstraint && (!typeSymbol.IsValueType || nullableValue))
    {
      return false;
    }

    if (typeParameterSymbol.HasUnmanagedTypeConstraint && (!typeSymbol.IsUnmanagedType || nullableValue))
    {
      return false;
    }

    if (typeParameterSymbol.HasConstructorConstraint && !HasPublicParameterlessConstructor(typeSymbol))
    {
      return false;
    }

    if (typeSymbol.IsRefLikeType)
    {
      return false;
    }

    foreach (ITypeSymbol constraintTypeSymbol in SubstitutedConstraints(typeParameterSymbol, namedTypeSymbol))
    {
      Conversion conversion = Compilation.ClassifyConversion(typeSymbol, constraintTypeSymbol);
      if (!conversion.Exists || !(conversion.IsIdentity || conversion.IsReference || conversion.IsBoxing))
      {
        return false;
      }
    }

    return true;
  }

  private static IEnumerable<ITypeSymbol> SubstitutedConstraints(ITypeParameterSymbol typeParameterSymbol, INamedTypeSymbol namedTypeSymbol)
  {
    Dictionary<ITypeParameterSymbol, ITypeSymbol> map = new(SymbolEqualityComparer.Default);
    INamedTypeSymbol definitionNamedTypeSymbol = namedTypeSymbol.OriginalDefinition;
    for (int index = 0; index < definitionNamedTypeSymbol.TypeParameters.Length; index++)
    {
      map[definitionNamedTypeSymbol.TypeParameters[index]] = namedTypeSymbol.TypeArguments[index];
    }

    foreach (ITypeSymbol typeSymbol in typeParameterSymbol.ConstraintTypes)
    {
      yield return Substitute(typeSymbol, map);
    }
  }

  private static ITypeSymbol Substitute(ITypeSymbol typeSymbol, Dictionary<ITypeParameterSymbol, ITypeSymbol> map) =>
    typeSymbol switch
    {
      ITypeParameterSymbol typeParameterSymbol when map.TryGetValue(typeParameterSymbol, out ITypeSymbol? boundTypeSymbol) => boundTypeSymbol,
      INamedTypeSymbol { IsGenericType: true, ContainingType: null or { IsGenericType: false } } namedTypeSymbol =>
        namedTypeSymbol.OriginalDefinition.Construct(namedTypeSymbol.TypeArguments.Select(argumentTypeSymbol => Substitute(argumentTypeSymbol, map)).ToArray()),
      _ => typeSymbol
    };

  private static bool HasPublicParameterlessConstructor(ITypeSymbol typeSymbol)
  {
    if (typeSymbol.IsValueType)
    {
      return true;
    }

    return typeSymbol is INamedTypeSymbol { IsAbstract: false } namedTypeSymbol
      && namedTypeSymbol.InstanceConstructors.Any(constructorMethodSymbol => constructorMethodSymbol.Parameters.Length == 0 && constructorMethodSymbol.DeclaredAccessibility == Accessibility.Public);
  }

  private static string HiddenSubtypeDetail(INamedTypeSymbol namedTypeSymbol) =>
    $"its subtype '{namedTypeSymbol.ToDisplayString()}' is private, protected, file-local, internal to another assembly, or generic " +
    "with type parameters the member type does not determine, so generated code cannot clone it; implement ICloneable " +
    "on that subtype, or make it accessible and closable from the member type";

  private bool CanCase(INamedTypeSymbol namedTypeSymbol) => CanName(namedTypeSymbol) && !(namedTypeSymbol.IsGenericType && namedTypeSymbol.IsDefinition);

  private static bool IsConcreteSubtype(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol targetNamedTypeSymbol, bool implementations)
  {
    if (namedTypeSymbol.IsAbstract || SymbolEqualityComparer.Default.Equals(namedTypeSymbol, targetNamedTypeSymbol))
    {
      return false;
    }

    if (!implementations)
    {
      return namedTypeSymbol.TypeKind == TypeKind.Class && Inherits(namedTypeSymbol, targetNamedTypeSymbol);
    }

    return namedTypeSymbol.TypeKind is TypeKind.Class or TypeKind.Struct
      && (namedTypeSymbol.AllInterfaces.Any(implementedNamedTypeSymbol => SymbolEqualityComparer.Default.Equals(implementedNamedTypeSymbol, targetNamedTypeSymbol)) || Inherits(namedTypeSymbol, targetNamedTypeSymbol));
  }

  private IEnumerable<INamedTypeSymbol> CandidateTypes(INamedTypeSymbol namedTypeSymbol)
  {
    IAssemblySymbol? assemblySymbol = namedTypeSymbol.OriginalDefinition.ContainingAssembly;
    if (assemblySymbol is null || SymbolEqualityComparer.Default.Equals(assemblySymbol, Compilation.Assembly) || IsFrameworkAssembly(assemblySymbol))
    {
      return SourceTypes;
    }

    IEnumerable<INamedTypeSymbol> candidates = SourceTypes.Concat(TypesOf(assemblySymbol));
    foreach (IAssemblySymbol referencedAssemblySymbol in AssembliesThatReference(assemblySymbol))
    {
      candidates = candidates.Concat(TypesOf(referencedAssemblySymbol));
    }

    return candidates;
  }

  private List<IAssemblySymbol> AssembliesThatReference(IAssemblySymbol assemblySymbol)
  {
    if (AssembliesReferencing.TryGetValue(assemblySymbol, out List<IAssemblySymbol>? cached))
    {
      return cached;
    }

    List<IAssemblySymbol> matches = [];
    foreach (IAssemblySymbol referencedAssemblySymbol in Compilation.SourceModule.ReferencedAssemblySymbols)
    {
      if (SymbolEqualityComparer.Default.Equals(referencedAssemblySymbol, assemblySymbol) || IsFrameworkAssembly(referencedAssemblySymbol))
      {
        continue;
      }

      if (referencedAssemblySymbol.Modules.Any(moduleSymbol => moduleSymbol.ReferencedAssemblySymbols.Contains(assemblySymbol, SymbolEqualityComparer.Default)))
      {
        matches.Add(referencedAssemblySymbol);
      }
    }

    AssembliesReferencing.Add(assemblySymbol, matches);
    return matches;
  }

  private List<INamedTypeSymbol> TypesOf(IAssemblySymbol assemblySymbol)
  {
    if (!AssemblyTypes.TryGetValue(assemblySymbol, out List<INamedTypeSymbol>? types))
    {
      types = [];
      CollectTypes(assemblySymbol.GlobalNamespace, types);
      AssemblyTypes.Add(assemblySymbol, types);
    }

    return types;
  }

  private static bool IsFrameworkAssembly(IAssemblySymbol assemblySymbol)
  {
    string name = assemblySymbol.Name;
    return name is "mscorlib" or "netstandard" or "System" or "Microsoft"
      || name.StartsWith("System.", StringComparison.Ordinal)
      || name.StartsWith("Microsoft.", StringComparison.Ordinal);
  }

  private static bool Inherits(INamedTypeSymbol namedTypeSymbol, ITypeSymbol typeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, typeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  private static int Depth(INamedTypeSymbol namedTypeSymbol)
  {
    int depth = 0;
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      depth++;
    }

    return depth;
  }
}
