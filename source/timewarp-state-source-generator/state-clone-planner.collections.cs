#region Purpose
// Rebuilds BCL collections and materializes collection interfaces.
#endregion

#region Design
// An element can point back to its collection and finish cloning it before the outer builder does.
// Immutable collections with shared elements stay shared. A collection subclass passes source.Comparer when a constructor accepts it. Collection interfaces switch on known implementations and fall back to List, HashSet, or Dictionary.

// Enumeration runs top to bottom, so push the copies back in reverse to keep the top on top.
// BCL cases are optional: a type that cannot be cloned here falls through to the materializing fallback. A
// non-sealed BCL type is matched only by exact runtime type, so an unknown subclass also falls through.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private void ClassifyCollection(Slot slot, INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind)
  {
    if (IsDictionaryKind(collectionKind))
    {
      if (!TryDictionaryArguments(namedTypeSymbol, out ITypeSymbol? typeSymbol, out ITypeSymbol? valueTypeSymbol))
      {
        Fail(slot, "the dictionary type arguments could not be resolved", LocationOf(namedTypeSymbol));
        return;
      }

      Slot keySlot = Build(typeSymbol!);
      Slot valueSlot = Build(valueTypeSymbol!);
      slot.Dependencies.Add(keySlot);
      slot.Dependencies.Add(valueSlot);
      if (keySlot.KindSlotKind == SlotKind.Error || valueSlot.KindSlotKind == SlotKind.Error)
      {
        Fail(slot, "a dictionary key or value cannot be cloned", LocationOf(namedTypeSymbol), keySlot.KindSlotKind == SlotKind.Error ? keySlot : valueSlot);
        return;
      }

      bool sharedElements = keySlot.KindSlotKind == SlotKind.Share && valueSlot.KindSlotKind == SlotKind.Share;
      if (sharedElements && collectionKind is CollectionKind.ImmutableDictionary or CollectionKind.ImmutableSortedDictionary or CollectionKind.FrozenDictionary)
      {
        slot.KindSlotKind = SlotKind.Share;
        return;
      }

      if (collectionKind == CollectionKind.DictionaryInterface)
      {
        ClassifyDictionaryInterface(slot, namedTypeSymbol, keySlot, valueSlot);
        return;
      }

      ClassifyDictionary(slot, namedTypeSymbol, collectionKind, keySlot, valueSlot);
      return;
    }

    if (!TryElementType(namedTypeSymbol, out ITypeSymbol? elementTypeTypeSymbol))
    {
      Fail(slot, "the collection element type could not be resolved", LocationOf(namedTypeSymbol));
      return;
    }

    Slot elementSlot = Build(elementTypeTypeSymbol!);
    slot.Dependencies.Add(elementSlot);
    if (elementSlot.KindSlotKind == SlotKind.Error)
    {
      Fail(slot, $"element '{elementTypeTypeSymbol!.ToDisplayString()}' cannot be cloned", LocationOf(namedTypeSymbol), elementSlot);
      return;
    }

    if (elementSlot.KindSlotKind == SlotKind.Share && IsImmutableKind(collectionKind))
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    if (collectionKind == CollectionKind.EnumerableInterface)
    {
      ClassifyEnumerableInterface(slot, namedTypeSymbol, elementSlot);
      return;
    }

    ClassifyEnumerableCollection(slot, namedTypeSymbol, collectionKind, elementSlot);
  }

  private static bool IsDictionaryKind(CollectionKind collectionKind) =>
    collectionKind is CollectionKind.Dictionary
      or CollectionKind.SortedDictionary
      or CollectionKind.SortedList
      or CollectionKind.ConcurrentDictionary
      or CollectionKind.ReadOnlyDictionary
      or CollectionKind.ImmutableDictionary
      or CollectionKind.ImmutableSortedDictionary
      or CollectionKind.FrozenDictionary
      or CollectionKind.DictionaryInterface;

  private static bool IsImmutableKind(CollectionKind collectionKind) =>
    collectionKind is CollectionKind.ImmutableArray
      or CollectionKind.ImmutableList
      or CollectionKind.ImmutableHashSet
      or CollectionKind.ImmutableSortedSet
      or CollectionKind.ImmutableQueue
      or CollectionKind.ImmutableStack
      or CollectionKind.FrozenSet;

  private void ClassifyDictionary(Slot slot, INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, Slot keySlot, Slot valueSlot)
  {
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    string keyName = keySlot.FullyQualified;
    string valueName = valueSlot.FullyQualified;
    string keyCopy = CopyExpression(keySlot, "pair.Key");
    string valueCopy = CopyExpression(valueSlot, "pair.Value");
    bool exact = SymbolEquals(namedTypeSymbol.OriginalDefinition, DefinitionName(collectionKind));
    List<string> lines =
    [
      $"if (map.TryGet(source, out {name}? existing))",
      "{",
      "  return existing;",
      "}"
    ];

    switch (collectionKind)
    {
      case CollectionKind.ImmutableDictionary:
      case CollectionKind.ImmutableSortedDictionary:
        string factory = collectionKind == CollectionKind.ImmutableDictionary ? "ImmutableDictionary" : "ImmutableSortedDictionary";
        lines.Add($"var builder = global::System.Collections.Immutable.{factory}.CreateBuilder<{keyName}, {valueName}>(source.KeyComparer, source.ValueComparer);");
        AppendForEachPair(lines, $"builder.Add({keyCopy}, {valueCopy});");
        lines.Add($"{name} clone = builder.ToImmutable();");
        AppendDeferredRegistration(lines);
        break;
      case CollectionKind.FrozenDictionary:
        lines.Add($"{GenericDictionary}<{keyName}, {valueName}> items = new(source.Count, source.Comparer);");
        AppendForEachPair(lines, $"items.Add({keyCopy}, {valueCopy});");
        lines.Add($"{name} clone = global::System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(items, source.Comparer);");
        AppendDeferredRegistration(lines);
        break;
      case CollectionKind.ReadOnlyDictionary:
        if (!exact)
        {
          Fail(slot, "a subclass of ReadOnlyDictionary cannot be rebuilt", LocationOf(namedTypeSymbol));
          return;
        }

        IPropertySymbol? dictionaryPropertySymbol = namedTypeSymbol.GetMembers("Dictionary").OfType<IPropertySymbol>().FirstOrDefault();
        Holder? holder = GetHolder(namedTypeSymbol.OriginalDefinition, out string? accessorProblem);
        if (dictionaryPropertySymbol?.GetMethod is null || holder is null)
        {
          Fail(slot, accessorProblem ?? "the wrapped dictionary cannot be accessed", LocationOf(namedTypeSymbol));
          return;
        }

        if (!holder.Methods.ContainsKey("get_Dictionary"))
        {
          holder.Methods.Add("get_Dictionary", "GetDictionary");
          holder.Members.Add(
            $"[{UnsafeAccessor}({UnsafeAccessorKind}.Method, Name = \"get_Dictionary\")] " +
            $"internal static extern {TypeText(dictionaryPropertySymbol.OriginalDefinition.Type, holder.Map)} GetDictionary({holder.Self} target);");
        }

        Slot wrappedSlot = Build(dictionaryPropertySymbol.Type);
        slot.Dependencies.Add(wrappedSlot);
        lines.Add($"var items = {holder.Name}{HolderArguments(namedTypeSymbol)}.GetDictionary(source);");
        lines.Add($"{name} clone = new({wrappedSlot.MethodName}(items, map));");
        AppendDeferredRegistration(lines);
        break;
      default:
        if (exact)
        {
          lines.Add(collectionKind switch
          {
            CollectionKind.SortedDictionary => $"{name} clone = new(source.Comparer);",
            CollectionKind.ConcurrentDictionary => $"{name} clone = new(source.Comparer);",
            _ => $"{name} clone = new(source.Count, source.Comparer);"
          });
        }
        else if (!TryEmitSubclassConstruction(namedTypeSymbol, collectionKind, lines, out string? problem))
        {
          Fail(slot, problem!, LocationOf(namedTypeSymbol));
          return;
        }

        lines.Add("map.Add(source, clone);");
        if (!exact)
        {
          AppendExtraFields(slot, namedTypeSymbol, lines, CollectionDefinition(namedTypeSymbol));
          if (slot.KindSlotKind == SlotKind.Error)
          {
            return;
          }

          lines.Add("clone.Clear();");
        }

        string add = collectionKind == CollectionKind.ConcurrentDictionary ? "TryAdd" : "Add";
        AppendForEachPair(lines, $"clone.{add}({keyCopy}, {valueCopy});");
        lines.Add("return clone;");
        break;
    }

    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements = lines;
  }

  private static void AppendDeferredRegistration(List<string> lines)
  {
    lines.Add("if (map.TryGet(source, out existing))");
    lines.Add("{");
    lines.Add("  return existing;");
    lines.Add("}");
    lines.Add("map.Add(source, clone);");
    lines.Add("return clone;");
  }

  private static void AppendForEachPair(List<string> lines, string statement)
  {
    lines.Add("foreach (var pair in source)");
    lines.Add("{");
    lines.Add($"  {statement}");
    lines.Add("}");
  }

  private static void AppendForEachItem(List<string> lines, string statement)
  {
    lines.Add("foreach (var item in source)");
    lines.Add("{");
    lines.Add($"  {statement}");
    lines.Add("}");
  }

  private void ClassifyEnumerableCollection(Slot slot, INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, Slot elementSlot)
  {
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    string elementName = elementSlot.FullyQualified;
    string copy = CopyExpression(elementSlot, "item");
    bool exact = SymbolEquals(namedTypeSymbol.OriginalDefinition, DefinitionName(collectionKind));
    List<string> lines = [];
    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements = lines;
    if (collectionKind == CollectionKind.ImmutableArray)
    {
      lines.Add("if (source.IsDefault)");
      lines.Add("{");
      lines.Add("  return default;");
      lines.Add("}");
      lines.Add($"var builder = global::System.Collections.Immutable.ImmutableArray.CreateBuilder<{elementName}>(source.Length);");
      AppendForEachItem(lines, $"builder.Add({copy});");
      lines.Add("return builder.MoveToImmutable();");
      return;
    }

    lines.Add($"if (map.TryGet(source, out {name}? existing))");
    lines.Add("{");
    lines.Add("  return existing;");
    lines.Add("}");
    switch (collectionKind)
    {
      case CollectionKind.ImmutableList:
      case CollectionKind.ImmutableHashSet:
      case CollectionKind.ImmutableSortedSet:
        string factory = collectionKind switch
        {
          CollectionKind.ImmutableHashSet => $"ImmutableHashSet.CreateBuilder<{elementName}>(source.KeyComparer)",
          CollectionKind.ImmutableSortedSet => $"ImmutableSortedSet.CreateBuilder<{elementName}>(source.KeyComparer)",
          _ => $"ImmutableList.CreateBuilder<{elementName}>()"
        };
        lines.Add($"var builder = global::System.Collections.Immutable.{factory};");
        AppendForEachItem(lines, $"builder.Add({copy});");
        lines.Add($"{name} clone = builder.ToImmutable();");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.ImmutableQueue:
        lines.Add($"{name} clone = {name}.Empty;");
        AppendForEachItem(lines, $"clone = clone.Enqueue({copy});");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.ImmutableStack:
        lines.Add($"{GenericList}<{elementName}> buffer = new();");
        AppendForEachItem(lines, $"buffer.Add({copy});");
        lines.Add($"{name} clone = {name}.Empty;");
        lines.Add("for (int index = buffer.Count - 1; index >= 0; index--)");
        lines.Add("{");
        lines.Add("  clone = clone.Push(buffer[index]);");
        lines.Add("}");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.FrozenSet:
        lines.Add($"{GenericList}<{elementName}> items = new(source.Count);");
        AppendForEachItem(lines, $"items.Add({copy});");
        lines.Add($"{name} clone = global::System.Collections.Frozen.FrozenSet.ToFrozenSet(items, source.Comparer);");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.ReadOnlyCollection:
        if (!exact)
        {
          Fail(slot, "a subclass of ReadOnlyCollection cannot be rebuilt", LocationOf(namedTypeSymbol));
          return;
        }

        lines.Add($"{GenericList}<{elementName}> items = new(source.Count);");
        lines.Add($"{name} clone = new(items);");
        lines.Add("map.Add(source, clone);");
        AppendForEachItem(lines, $"items.Add({copy});");
        lines.Add("return clone;");
        return;
    }

    if (exact)
    {
      lines.Add(collectionKind switch
      {
        CollectionKind.List or CollectionKind.Stack or CollectionKind.Queue => $"{name} clone = new(source.Count);",
        CollectionKind.HashSet or CollectionKind.SortedSet => $"{name} clone = new(source.Comparer);",
        _ => $"{name} clone = new();"
      });
    }
    else if (!TryEmitSubclassConstruction(namedTypeSymbol, collectionKind, lines, out string? problem))
    {
      Fail(slot, problem!, LocationOf(namedTypeSymbol));
      return;
    }

    lines.Add("map.Add(source, clone);");
    if (!exact)
    {
      AppendExtraFields(slot, namedTypeSymbol, lines, CollectionDefinition(namedTypeSymbol));
      if (slot.KindSlotKind == SlotKind.Error)
      {
        return;
      }

      lines.Add("clone.Clear();");
    }

    switch (collectionKind)
    {
      case CollectionKind.Stack:
        lines.Add($"{elementName}[] buffer = source.ToArray();");
        lines.Add("for (int index = buffer.Length - 1; index >= 0; index--)");
        lines.Add("{");
        lines.Add($"  clone.Push({CopyExpression(elementSlot, "buffer[index]")});");
        lines.Add("}");
        break;
      case CollectionKind.Queue:
        AppendForEachItem(lines, $"clone.Enqueue({copy});");
        break;
      case CollectionKind.LinkedList:
        AppendForEachItem(lines, $"clone.AddLast({copy});");
        break;
      case CollectionKind.List when exact && elementSlot.KindSlotKind == SlotKind.Share:
        lines.Add("clone.AddRange(source);");
        break;
      default:
        AppendForEachItem(lines, $"clone.Add({copy});");
        break;
    }

    lines.Add("return clone;");
  }

  private void ClassifyEnumerableInterface(Slot slot, INamedTypeSymbol namedTypeSymbol, Slot elementSlot)
  {
    slot.KindSlotKind = SlotKind.Clone;
    slot.IsDispatch = true;
    ITypeSymbol typeSymbol = elementSlot.TypeSymbol;
    AddCase(slot, Compilation.CreateArrayTypeSymbol(typeSymbol), "array", required: false, guard: false);
    foreach (string metadataName in EnumerableCaseTypes)
    {
      AddConstructedCase(slot, metadataName, [typeSymbol]);
    }

    foreach (INamedTypeSymbol implementationNamedTypeSymbol in FindImplementations(namedTypeSymbol))
    {
      AddCase(slot, implementationNamedTypeSymbol, "typed", required: true, guard: false);
    }

    bool isSet = SymbolEquals(namedTypeSymbol.OriginalDefinition, "System.Collections.Generic.ISet`1")
      || SymbolEquals(namedTypeSymbol.OriginalDefinition, "System.Collections.Generic.IReadOnlySet`1");
    string definition = isSet ? "System.Collections.Generic.HashSet`1" : "System.Collections.Generic.List`1";
    INamedTypeSymbol? fallbackNamedTypeSymbol = CatalogStateCloneTypeCatalog.Resolve(definition)?.Construct(typeSymbol);
    if (fallbackNamedTypeSymbol is null || !Compilation.HasImplicitConversion(fallbackNamedTypeSymbol, namedTypeSymbol))
    {
      return;
    }

    slot.Fallback = MaterializeFallback(
      fallbackNamedTypeSymbol,
      "foreach (var item in source)",
      $"materialized.Add({CopyExpression(elementSlot, "item")});");
  }

  private void ClassifyDictionaryInterface(Slot slot, INamedTypeSymbol namedTypeSymbol, Slot keySlot, Slot valueSlot)
  {
    slot.KindSlotKind = SlotKind.Clone;
    slot.IsDispatch = true;
    ITypeSymbol[] arguments = [keySlot.TypeSymbol, valueSlot.TypeSymbol];
    foreach (string metadataName in DictionaryCaseTypes)
    {
      AddConstructedCase(slot, metadataName, arguments);
    }

    foreach (INamedTypeSymbol implementationNamedTypeSymbol in FindImplementations(namedTypeSymbol))
    {
      AddCase(slot, implementationNamedTypeSymbol, "typed", required: true, guard: false);
    }

    INamedTypeSymbol? fallbackNamedTypeSymbol = CatalogStateCloneTypeCatalog.Resolve("System.Collections.Generic.Dictionary`2")?.Construct(arguments);
    if (fallbackNamedTypeSymbol is null || !Compilation.HasImplicitConversion(fallbackNamedTypeSymbol, namedTypeSymbol))
    {
      return;
    }

    slot.Fallback = MaterializeFallback(
      fallbackNamedTypeSymbol,
      "foreach (var pair in source)",
      $"materialized.Add({CopyExpression(keySlot, "pair.Key")}, {CopyExpression(valueSlot, "pair.Value")});");
  }

  private static List<string> MaterializeFallback(INamedTypeSymbol namedTypeSymbol, string loop, string add) =>
  [
    "{",
    $"  {namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat)} materialized = new();",
    "  map.Add(source, materialized);",
    $"  {loop}",
    "  {",
    $"    {add}",
    "  }",
    "  return materialized;",
    "}"
  ];

  private static readonly string[] EnumerableCaseTypes =
  [
    "System.Collections.Generic.List`1",
    "System.Collections.Generic.HashSet`1",
    "System.Collections.Generic.SortedSet`1",
    "System.Collections.Generic.LinkedList`1",
    "System.Collections.Generic.Queue`1",
    "System.Collections.Generic.Stack`1",
    "System.Collections.ObjectModel.ObservableCollection`1",
    "System.Collections.ObjectModel.Collection`1",
    "System.Collections.ObjectModel.ReadOnlyCollection`1",
    "System.Collections.Immutable.ImmutableArray`1",
    "System.Collections.Immutable.ImmutableList`1",
    "System.Collections.Immutable.ImmutableHashSet`1",
    "System.Collections.Immutable.ImmutableSortedSet`1",
    "System.Collections.Immutable.ImmutableQueue`1",
    "System.Collections.Immutable.ImmutableStack`1",
    "System.Collections.Frozen.FrozenSet`1"
  ];

  private static readonly string[] DictionaryCaseTypes =
  [
    "System.Collections.Generic.Dictionary`2",
    "System.Collections.Generic.SortedDictionary`2",
    "System.Collections.Generic.SortedList`2",
    "System.Collections.Concurrent.ConcurrentDictionary`2",
    "System.Collections.ObjectModel.ReadOnlyDictionary`2",
    "System.Collections.Immutable.ImmutableDictionary`2",
    "System.Collections.Immutable.ImmutableSortedDictionary`2",
    "System.Collections.Frozen.FrozenDictionary`2"
  ];

  private void AddConstructedCase(Slot slot, string metadataName, ITypeSymbol[] arguments)
  {
    INamedTypeSymbol? namedTypeSymbol = CatalogStateCloneTypeCatalog.Resolve(metadataName);
    if (namedTypeSymbol is null || namedTypeSymbol.Arity != arguments.Length)
    {
      return;
    }

    INamedTypeSymbol constructedNamedTypeSymbol = namedTypeSymbol.Construct(arguments);
    bool guard = constructedNamedTypeSymbol.TypeKind == TypeKind.Class && !constructedNamedTypeSymbol.IsSealed && !constructedNamedTypeSymbol.IsAbstract;
    AddCase(slot, constructedNamedTypeSymbol, "typed", required: false, guard);
  }

  private void AddCase(Slot parentSlot, ITypeSymbol typeSymbol, string variable, bool required, bool guard)
  {
    if (!CanName(typeSymbol) || !Compilation.HasImplicitConversion(typeSymbol, parentSlot.TypeSymbol))
    {
      return;
    }

    Slot slot = Build(typeSymbol);
    if (slot.KindSlotKind == SlotKind.Error && !required)
    {
      return;
    }

    parentSlot.Dependencies.Add(slot);
    parentSlot.Cases.Add(new CaseRequest(typeSymbol, variable, 0, guard));
  }

}
