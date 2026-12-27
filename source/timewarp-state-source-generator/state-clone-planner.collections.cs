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
    if (collectionKind.IsDictionary)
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
      if (sharedElements && collectionKind.IsImmutable)
      {
        slot.KindSlotKind = SlotKind.Share;
        return;
      }

      if (collectionKind.IsInterface)
      {
        ClassifyDictionaryInterface(slot, namedTypeSymbol, collectionKind, keySlot, valueSlot);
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

    if (elementSlot.KindSlotKind == SlotKind.Share && collectionKind.IsImmutable)
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    if (collectionKind.IsInterface)
    {
      ClassifyEnumerableInterface(slot, namedTypeSymbol, collectionKind, elementSlot);
      return;
    }

    ClassifyEnumerableCollection(slot, namedTypeSymbol, collectionKind, elementSlot);
  }

  private void ClassifyDictionary(Slot slot, INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, Slot keySlot, Slot valueSlot)
  {
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    string keyName = keySlot.FullyQualified;
    string valueName = valueSlot.FullyQualified;
    string keyCopy = CopyExpression(keySlot, "pair.Key");
    string valueCopy = CopyExpression(valueSlot, "pair.Value");
    bool exact = SymbolEquals(namedTypeSymbol.OriginalDefinition, collectionKind.MetadataName);
    List<string> lines =
    [
      $"if (map.TryGet(source, out {name}? existing))",
      "{",
      "  return existing;",
      "}"
    ];

    switch (collectionKind.CloneCreation)
    {
      case CollectionKind.Creation.Builder:
        lines.Add($"var builder = global::{collectionKind.Factory}.CreateBuilder<{keyName}, {valueName}>({collectionKind.Comparer});");
        AppendForEachPair(lines, $"builder.{collectionKind.AddMethod}({keyCopy}, {valueCopy});");
        lines.Add($"{name} clone = builder.ToImmutable();");
        AppendDeferredRegistration(lines);
        break;
      case CollectionKind.Creation.FrozenDictionary:
        lines.Add($"{GenericDictionary}<{keyName}, {valueName}> items = new(source.Count, {collectionKind.Comparer});");
        AppendForEachPair(lines, $"items.{collectionKind.AddMethod}({keyCopy}, {valueCopy});");
        lines.Add($"{name} clone = global::{collectionKind.Factory}.ToFrozenDictionary(items, {collectionKind.Comparer});");
        AppendDeferredRegistration(lines);
        break;
      case CollectionKind.Creation.ReadOnlyDictionary:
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
          lines.Add($"{name} clone = new({collectionKind.ConstructorArguments});");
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

        AppendForEachPair(lines, $"clone.{collectionKind.AddMethod}({keyCopy}, {valueCopy});");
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
    bool exact = SymbolEquals(namedTypeSymbol.OriginalDefinition, collectionKind.MetadataName);
    List<string> lines = [];
    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements = lines;
    if (collectionKind.CloneCreation == CollectionKind.Creation.ImmutableArray)
    {
      lines.Add("if (source.IsDefault)");
      lines.Add("{");
      lines.Add("  return default;");
      lines.Add("}");
      lines.Add($"var builder = global::{collectionKind.Factory}.CreateBuilder<{elementName}>(source.Length);");
      AppendForEachItem(lines, $"builder.{collectionKind.AddMethod}({copy});");
      lines.Add("return builder.MoveToImmutable();");
      return;
    }

    lines.Add($"if (map.TryGet(source, out {name}? existing))");
    lines.Add("{");
    lines.Add("  return existing;");
    lines.Add("}");
    switch (collectionKind.CloneCreation)
    {
      case CollectionKind.Creation.Builder:
        lines.Add($"var builder = global::{collectionKind.Factory}.CreateBuilder<{elementName}>({collectionKind.Comparer});");
        AppendForEachItem(lines, $"builder.{collectionKind.AddMethod}({copy});");
        lines.Add($"{name} clone = builder.ToImmutable();");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.Creation.ImmutableQueue:
        lines.Add($"{name} clone = {name}.Empty;");
        AppendForEachItem(lines, $"clone = clone.{collectionKind.AddMethod}({copy});");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.Creation.ImmutableStack:
        lines.Add($"{GenericList}<{elementName}> buffer = new();");
        AppendForEachItem(lines, $"buffer.Add({copy});");
        lines.Add($"{name} clone = {name}.Empty;");
        lines.Add("for (int index = buffer.Count - 1; index >= 0; index--)");
        lines.Add("{");
        lines.Add($"  clone = clone.{collectionKind.AddMethod}(buffer[index]);");
        lines.Add("}");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.Creation.FrozenSet:
        lines.Add($"{GenericList}<{elementName}> items = new(source.Count);");
        AppendForEachItem(lines, $"items.{collectionKind.AddMethod}({copy});");
        lines.Add($"{name} clone = global::{collectionKind.Factory}.ToFrozenSet(items, {collectionKind.Comparer});");
        AppendDeferredRegistration(lines);
        return;
      case CollectionKind.Creation.ReadOnlyCollection:
        if (!exact)
        {
          Fail(slot, "a subclass of ReadOnlyCollection cannot be rebuilt", LocationOf(namedTypeSymbol));
          return;
        }

        lines.Add($"{GenericList}<{elementName}> items = new(source.Count);");
        lines.Add($"{name} clone = new(items);");
        lines.Add("map.Add(source, clone);");
        AppendForEachItem(lines, $"items.{collectionKind.AddMethod}({copy});");
        lines.Add("return clone;");
        return;
    }

    if (exact)
    {
      lines.Add($"{name} clone = new({collectionKind.ConstructorArguments});");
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

    if (collectionKind.CloneCreation == CollectionKind.Creation.Stack)
    {
      lines.Add($"{elementName}[] buffer = source.ToArray();");
      lines.Add("for (int index = buffer.Length - 1; index >= 0; index--)");
      lines.Add("{");
      lines.Add($"  clone.{collectionKind.AddMethod}({CopyExpression(elementSlot, "buffer[index]")});");
      lines.Add("}");
    }
    else if (collectionKind.CloneCreation == CollectionKind.Creation.List && exact && elementSlot.KindSlotKind == SlotKind.Share)
    {
      lines.Add("clone.AddRange(source);");
    }
    else
    {
      AppendForEachItem(lines, $"clone.{collectionKind.AddMethod}({copy});");
    }

    lines.Add("return clone;");
  }

  private void ClassifyEnumerableInterface(Slot slot, INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, Slot elementSlot)
  {
    slot.KindSlotKind = SlotKind.Clone;
    slot.IsDispatch = true;
    ITypeSymbol typeSymbol = elementSlot.TypeSymbol;
    AddCase(slot, Compilation.CreateArrayTypeSymbol(typeSymbol), "array", required: false, guard: false);
    foreach (CollectionKind caseCollectionKind in CollectionKind.EnumerableCases)
    {
      AddConstructedCase(slot, caseCollectionKind.MetadataName, [typeSymbol]);
    }

    foreach (INamedTypeSymbol implementationNamedTypeSymbol in FindImplementations(namedTypeSymbol))
    {
      AddCase(slot, implementationNamedTypeSymbol, "typed", required: true, guard: false);
    }

    bool isSet = collectionKind.CloneCreation == CollectionKind.Creation.SetInterface;
    string definition = isSet ? CollectionKind.HashSetName : CollectionKind.ListName;
    INamedTypeSymbol? fallbackNamedTypeSymbol = CatalogStateCloneTypeCatalog.Resolve(definition)?.Construct(typeSymbol);
    if (fallbackNamedTypeSymbol is null || !Compilation.HasImplicitConversion(fallbackNamedTypeSymbol, namedTypeSymbol))
    {
      return;
    }

    slot.Fallback = MaterializeFallback(
      fallbackNamedTypeSymbol,
      "foreach (var item in source)",
      $"materialized.{collectionKind.AddMethod}({CopyExpression(elementSlot, "item")});");
  }

  private void ClassifyDictionaryInterface(Slot slot, INamedTypeSymbol namedTypeSymbol, CollectionKind collectionKind, Slot keySlot, Slot valueSlot)
  {
    slot.KindSlotKind = SlotKind.Clone;
    slot.IsDispatch = true;
    ITypeSymbol[] arguments = [keySlot.TypeSymbol, valueSlot.TypeSymbol];
    foreach (CollectionKind caseCollectionKind in CollectionKind.DictionaryCases)
    {
      AddConstructedCase(slot, caseCollectionKind.MetadataName, arguments);
    }

    foreach (INamedTypeSymbol implementationNamedTypeSymbol in FindImplementations(namedTypeSymbol))
    {
      AddCase(slot, implementationNamedTypeSymbol, "typed", required: true, guard: false);
    }

    INamedTypeSymbol? fallbackNamedTypeSymbol = CatalogStateCloneTypeCatalog.Resolve(CollectionKind.DictionaryName)?.Construct(arguments);
    if (fallbackNamedTypeSymbol is null || !Compilation.HasImplicitConversion(fallbackNamedTypeSymbol, namedTypeSymbol))
    {
      return;
    }

    slot.Fallback = MaterializeFallback(
      fallbackNamedTypeSymbol,
      "foreach (var pair in source)",
      $"materialized.{collectionKind.AddMethod}({CopyExpression(keySlot, "pair.Key")}, {CopyExpression(valueSlot, "pair.Value")});");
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
    parentSlot.Cases.Add(new CaseRequest(typeSymbol, variable, guard));
  }

}
