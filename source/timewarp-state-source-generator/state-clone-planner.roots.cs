#region Purpose
// Finds State<T> and [GenerateClone] roots, including closed constructions of open generic definitions.
#endregion

#region Design
// Both closed-construction scans walk GenericNameSyntax with a name set and a predicate. Open generic states that do not implement ICloneable fail at the definition. ICloneable states are remembered and not cloned field by field.

// Only generic definitions marked [GenerateClone] need closed constructions, so only their names are bound.
// Closed constructions of an ICloneable open generic state are nameable services. The open definition is not.
// A value with nothing to copy is Share. A [GenerateClone] or state root still needs a Clone method.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private static void CollectTypes(INamespaceSymbol namespaceSymbol, List<INamedTypeSymbol> types)
  {
    foreach (INamespaceSymbol childNamespaceSymbol in namespaceSymbol.GetNamespaceMembers())
    {
      CollectTypes(childNamespaceSymbol, types);
    }

    foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
    {
      CollectNestedTypes(namedTypeSymbol, types);
    }
  }

  private static void CollectNestedTypes(INamedTypeSymbol namedTypeSymbol, List<INamedTypeSymbol> types)
  {
    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      CollectNestedTypes(nestedNamedTypeSymbol, types);
    }

    types.Add(namedTypeSymbol);
  }

  private void CollectClosedGenerateCloneTypes() =>
    CollectClosedGenericNames(GenericCloneNames, static (stateClonePlanner, namedTypeSymbol) =>
    {
      if (HasGenerateClone(namedTypeSymbol.OriginalDefinition))
      {
        stateClonePlanner.Consider(namedTypeSymbol);
      }
    });

  private static bool ContainsTypeParameter(ITypeSymbol typeSymbol) =>
    typeSymbol switch
    {
      ITypeParameterSymbol => true,
      IArrayTypeSymbol arrayTypeSymbol => ContainsTypeParameter(arrayTypeSymbol.ElementType),
      INamedTypeSymbol namedTypeSymbol => namedTypeSymbol.TypeArguments.Any(ContainsTypeParameter),
      _ => false
    };

  private void CollectClosedICloneableStates()
  {
    if (OpenGenericICloneableStates.Count == 0)
    {
      return;
    }

    HashSet<string> names = new(StringComparer.Ordinal);
    foreach (INamedTypeSymbol namedTypeSymbol in OpenGenericICloneableStates)
    {
      names.Add(namedTypeSymbol.Name);
    }

    CollectClosedGenericNames(names, static (stateClonePlanner, namedTypeSymbol) =>
    {
      if (!stateClonePlanner.IsOpenGenericICloneableState(namedTypeSymbol.OriginalDefinition) || !stateClonePlanner.ImplementsICloneable(namedTypeSymbol))
      {
        return;
      }

      stateClonePlanner.RememberICloneableState(namedTypeSymbol);
    });
  }

  private void CollectClosedGenericNames(HashSet<string> names, Action<StateClonePlanner, INamedTypeSymbol> accept)
  {
    if (names.Count == 0)
    {
      return;
    }

    foreach (SyntaxTree syntaxTree in Compilation.SyntaxTrees)
    {
      PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
      SemanticModel? semanticModel = null;
      foreach (GenericNameSyntax genericNameSyntax in syntaxTree.GetRoot(PlanningCancellationCancellationToken).DescendantNodes().OfType<GenericNameSyntax>())
      {
        if (!names.Contains(genericNameSyntax.Identifier.ValueText))
        {
          continue;
        }

        PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
        semanticModel ??= Compilation.GetSemanticModel(syntaxTree);
        if (semanticModel.GetSymbolInfo(genericNameSyntax, PlanningCancellationCancellationToken).Symbol is not INamedTypeSymbol namedTypeSymbol)
        {
          continue;
        }

        if (namedTypeSymbol.IsUnboundGenericType || namedTypeSymbol.TypeArguments.Any(ContainsTypeParameter))
        {
          continue;
        }

        accept(this, namedTypeSymbol);
      }
    }
  }

  private bool IsOpenGenericICloneableState(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (INamedTypeSymbol openNamedTypeSymbol in OpenGenericICloneableStates)
    {
      if (SymbolEqualityComparer.Default.Equals(openNamedTypeSymbol, namedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  private void Consider(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.TypeKind is TypeKind.Interface or TypeKind.Delegate or TypeKind.Enum)
    {
      return;
    }

    if (namedTypeSymbol.IsAbstract || namedTypeSymbol.SpecialType == SpecialType.System_Object)
    {
      return;
    }

    bool isState = IsState(namedTypeSymbol);
    if (namedTypeSymbol.IsGenericType && namedTypeSymbol.IsDefinition)
    {
      if (HasGenerateClone(namedTypeSymbol))
      {
        GenericCloneNames.Add(namedTypeSymbol.Name);
      }

      if (isState && ImplementsICloneable(namedTypeSymbol))
      {
        OpenGenericICloneableStates.Add(namedTypeSymbol);
      }

      if (isState && !ImplementsICloneable(namedTypeSymbol))
      {
        Slot openSlot = GetOrCreate(namedTypeSymbol);
        openSlot.IsRoot = true;
        Fail(openSlot, "the state is an open generic", LocationOf(namedTypeSymbol));
        Roots.Add(openSlot);
      }

      return;
    }

    if (isState && ImplementsICloneable(namedTypeSymbol))
    {
      RememberICloneableState(namedTypeSymbol);
      return;
    }

    if (!isState && !HasGenerateClone(namedTypeSymbol) && !HasGenerateClone(namedTypeSymbol.OriginalDefinition))
    {
      return;
    }

    Slot slot = Build(namedTypeSymbol);
    if (slot.IsValueType && slot.KindSlotKind == SlotKind.Share)
    {
      slot.KindSlotKind = SlotKind.Clone;
      slot.Statements = ["return source;"];
    }

    if (slot.IsRoot)
    {
      slot.RegisterState |= isState;
      return;
    }

    slot.IsRoot = true;
    slot.RegisterState = isState;
    Roots.Add(slot);
  }

}
