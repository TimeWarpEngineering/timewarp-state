#region Purpose
// Builds one slot per normalized type and classifies it.
#endregion

#region Design
// Normalize drops tuple underlying types and nullable annotations so one slot serves both. Classification order is shared, pointer, array, ICloneable, nullable, KeyValuePair, ValueTuple, StringBuilder, collection, interface, unmanaged, then object. A non-sealed class wraps its clone in a runtime-type dispatch.

// A non-sealed class can hold a subtype at run time. The old reflection cloner cloned by runtime type, so the
// generated cloner dispatches: known derived types, then the exact cloner. A known BCL collection keeps
// materializing unknown subclasses into itself; any other known subtype the switch cannot name is TWSG002, and a
// subtype the generator never saw throws.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private Slot Build(ITypeSymbol typeSymbol)
  {
    typeSymbol = Normalize(typeSymbol);
    if (Slots.TryGetValue(typeSymbol, out Slot? existingSlot))
    {
      return existingSlot;
    }

    Slot slot = GetOrCreate(typeSymbol);
    Classify(slot, typeSymbol);
    if (slot.KindSlotKind == SlotKind.Clone && !slot.IsDispatch && !slot.IsCloneable && typeSymbol is INamedTypeSymbol namedTypeSymbol)
    {
      WrapForRuntimeType(slot, namedTypeSymbol);
    }

    return slot;
  }

  private static ITypeSymbol Normalize(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol { IsTupleType: true, TupleUnderlyingType: { } namedTypeSymbol })
    {
      typeSymbol = namedTypeSymbol;
    }

    return typeSymbol.WithNullableAnnotation(NullableAnnotation.None);
  }

  private Slot GetOrCreate(ITypeSymbol typeSymbol)
  {
    typeSymbol = Normalize(typeSymbol);
    if (Slots.TryGetValue(typeSymbol, out Slot? existingSlot))
    {
      return existingSlot;
    }

    string fullyQualified = typeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    Slot slot = new()
    {
      TypeSymbol = typeSymbol,
      FullyQualified = fullyQualified,
      MethodName = UniqueName("Clone_" + Sanitize(typeSymbol.ToDisplayString()), fullyQualified),
      IsValueType = typeSymbol.IsValueType,
      KindSlotKind = SlotKind.Pending
    };
    Slots.Add(typeSymbol, slot);
    return slot;
  }

  private void Classify(Slot slot, ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IErrorTypeSymbol || typeSymbol.TypeKind == TypeKind.Error)
    {
      Fail(slot, "the type could not be resolved", LocationOf(typeSymbol));
      return;
    }

    if (typeSymbol.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer)
    {
      Fail(slot, "pointer types are not supported", LocationOf(typeSymbol));
      return;
    }

    if (IsShared(typeSymbol))
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
    {
      ClassifyArray(slot, arrayTypeSymbol);
      return;
    }

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
    {
      Fail(slot, $"type '{typeSymbol.ToDisplayString()}' is not supported", LocationOf(typeSymbol));
      return;
    }

    if (!CanNameDeep(namedTypeSymbol))
    {
      Fail(slot, $"'{namedTypeSymbol.ToDisplayString()}' is not accessible to generated code", LocationOf(namedTypeSymbol));
      return;
    }

    if (ImplementsICloneable(namedTypeSymbol))
    {
      ClassifyCloneable(slot, namedTypeSymbol);
      return;
    }

    if (namedTypeSymbol.SpecialType == SpecialType.System_Object)
    {
      Fail(slot, "System.Object can hold any runtime value", LocationOf(namedTypeSymbol));
      return;
    }

    if (namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
    {
      ClassifyNullable(slot, namedTypeSymbol);
      return;
    }

    if (SymbolEquals(namedTypeSymbol.OriginalDefinition, "System.Collections.Generic.KeyValuePair`2"))
    {
      ClassifyKeyValuePair(slot, namedTypeSymbol);
      return;
    }

    if (IsValueTuple(namedTypeSymbol))
    {
      ClassifyTuple(slot, namedTypeSymbol);
      return;
    }

    if (SymbolEquals(namedTypeSymbol, "System.Text.StringBuilder"))
    {
      ClassifyStringBuilder(slot, namedTypeSymbol);
      return;
    }

    CollectionKind collectionKind = CollectionKindOf(namedTypeSymbol);
    if (collectionKind != CollectionKind.None)
    {
      ClassifyCollection(slot, namedTypeSymbol, collectionKind);
      return;
    }

    if (namedTypeSymbol.TypeKind == TypeKind.Interface || namedTypeSymbol.IsAbstract)
    {
      ClassifyInterface(slot, namedTypeSymbol);
      return;
    }

    if (namedTypeSymbol.IsRefLikeType)
    {
      Fail(slot, "ref structs are not supported", LocationOf(namedTypeSymbol));
      return;
    }

    if (namedTypeSymbol.IsValueType && namedTypeSymbol.IsUnmanagedType)
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    ClassifyObject(slot, namedTypeSymbol);
  }

  private void WrapForRuntimeType(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.TypeKind != TypeKind.Class || namedTypeSymbol.IsSealed || namedTypeSymbol.IsAbstract || namedTypeSymbol.IsStatic)
    {
      return;
    }

    bool knownCollection = MatchConcrete(namedTypeSymbol) != CollectionKind.None;
    if (!knownCollection && FindHiddenSubtype(namedTypeSymbol, implementations: false) is { } hiddenNamedTypeSymbol)
    {
      Fail(slot, HiddenSubtypeDetail(hiddenNamedTypeSymbol), LocationOf(hiddenNamedTypeSymbol));
      return;
    }

    List<INamedTypeSymbol> derived = FindDerived(namedTypeSymbol);
    if (knownCollection && derived.Count == 0)
    {
      return;
    }

    string exactName = slot.MethodName + "_Exact";
    UsedNames.Add(exactName);
    slot.ExactSlot = new Slot
    {
      TypeSymbol = namedTypeSymbol,
      FullyQualified = slot.FullyQualified,
      MethodName = exactName,
      KindSlotKind = SlotKind.Clone,
      Statements = slot.Statements
    };
    slot.ExactIsFallback = knownCollection;
    slot.IsDispatch = true;
    slot.Statements = null;
    foreach (INamedTypeSymbol subtypeNamedTypeSymbol in derived)
    {
      AddCase(slot, subtypeNamedTypeSymbol, "typed", required: true, guard: false);
    }
  }

}
