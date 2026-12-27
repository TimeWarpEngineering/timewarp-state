#region Purpose
// Clones ordinary objects by construction plus field writes.
#endregion

#region Design
// Even valid metadata may omit private fields. Field-like events have hidden storage in source too.
// A recursive field reaches a pending slot, so only completed Share slots qualify.
// A value type with nothing to copy is shared. CloneShared members are assigned by reference and are not classified. Ignored members keep the constructor value. Metadata types are checked before any field is copied.

// Referenced assemblies do not expose <Prop>k__BackingField through GetMembers. The getter is still
// CompilerGenerated, and the field name is fixed, so copy those properties the same way.
// Copy the reference (or the whole value) without classifying the member type. Classification is what rejects
// an interface with no visible implementation and a framework type whose private fields cannot be seen.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private void ClassifyInterface(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    if (FindHiddenSubtype(namedTypeSymbol, implementations: true) is { } hiddenNamedTypeSymbol)
    {
      Fail(slot, HiddenSubtypeDetail(hiddenNamedTypeSymbol), LocationOf(hiddenNamedTypeSymbol));
      return;
    }

    List<INamedTypeSymbol> implementations = FindImplementations(namedTypeSymbol);
    if (implementations.Count == 0 && !AssignableTo(namedTypeSymbol, "System.ICloneable"))
    {
      Fail(slot, $"interface or abstract type '{namedTypeSymbol.ToDisplayString()}' has no implementation the generator can see", LocationOf(namedTypeSymbol));
      return;
    }

    slot.KindSlotKind = SlotKind.Clone;
    slot.IsDispatch = true;
    foreach (INamedTypeSymbol implementationNamedTypeSymbol in implementations)
    {
      AddCase(slot, implementationNamedTypeSymbol, "typed", required: true, guard: false);
    }
  }

  private bool CanShareSealedObject(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.TypeKind != TypeKind.Class || !namedTypeSymbol.IsSealed)
    {
      return false;
    }

    foreach (INamedTypeSymbol currentNamedTypeSymbol in EnumerateHierarchy(namedTypeSymbol, null))
    {
      if (!IsFromSource(currentNamedTypeSymbol) ||
          currentNamedTypeSymbol.GetMembers().Any(symbol => symbol is IEventSymbol { IsStatic: false }))
      {
        return false;
      }
    }

    foreach (IFieldSymbol fieldSymbol in EnumerateFields(namedTypeSymbol, null))
    {
      if (!fieldSymbol.IsReadOnly || IsIgnored(fieldSymbol) || IsCloneShared(fieldSymbol) ||
          Build(fieldSymbol.Type).KindSlotKind != SlotKind.Share)
      {
        return false;
      }
    }

    return true;
  }

  private void ClassifyObject(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    if (CanShareSealedObject(namedTypeSymbol))
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    List<string> lines = [];
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    if (!namedTypeSymbol.IsValueType)
    {
      lines.Add($"if (map.TryGet(source, out {name}? existing))");
      lines.Add("{");
      lines.Add("  return existing;");
      lines.Add("}");
      if (!TryEmitConstruction(namedTypeSymbol, lines, out string? problem))
      {
        Fail(slot, problem!, LocationOf(namedTypeSymbol));
        return;
      }

      lines.Add("map.Add(source, clone);");
    }
    else
    {
      lines.Add($"{name} clone = source;");
    }

    bool copied = AppendExtraFields(slot, namedTypeSymbol, lines, stopBeforeNamedTypeSymbol: null);
    if (slot.KindSlotKind == SlotKind.Error)
    {
      return;
    }

    if (namedTypeSymbol.IsValueType && !copied)
    {
      slot.KindSlotKind = SlotKind.Share;
      slot.Statements = null;
      return;
    }

    slot.KindSlotKind = SlotKind.Clone;
    lines.Add("return clone;");
    slot.Statements = lines;
  }

  private bool AppendExtraFields(Slot slot, INamedTypeSymbol namedTypeSymbol, List<string> lines, INamedTypeSymbol? stopBeforeNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol currentNamedTypeSymbol in EnumerateHierarchy(namedTypeSymbol, stopBeforeNamedTypeSymbol))
    {
      if (IsFromSource(currentNamedTypeSymbol))
      {
        continue;
      }

      string? problem = MetadataProblem(currentNamedTypeSymbol);
      if (problem is not null)
      {
        Fail(slot, problem, SourceLocation(namedTypeSymbol));
        return false;
      }
    }

    bool copied = false;
    HashSet<ISymbol> copiedMembers = new(SymbolEqualityComparer.Default);
    foreach (IFieldSymbol fieldSymbol in EnumerateFields(namedTypeSymbol, stopBeforeNamedTypeSymbol))
    {
      if (fieldSymbol.AssociatedSymbol is not null)
      {
        copiedMembers.Add(fieldSymbol.AssociatedSymbol);
      }

      bool shared = IsCloneShared(fieldSymbol);
      if (!shared && IsIgnored(fieldSymbol))
      {
        continue;
      }

      CloneMember cloneMember = new(fieldSymbol.Type, fieldSymbol.OriginalDefinition.Type, fieldSymbol.Name, fieldSymbol.ContainingType, FieldLocation(fieldSymbol));
      if (!AppendMember(slot, namedTypeSymbol, lines, cloneMember, shared, ref copied))
      {
        return copied;
      }
    }

    foreach ((IPropertySymbol propertySymbol, INamedTypeSymbol declaringTypeNamedTypeSymbol) in EnumerateAutoProperties(namedTypeSymbol, stopBeforeNamedTypeSymbol))
    {
      if (!copiedMembers.Add(propertySymbol))
      {
        continue;
      }

      bool shared = HasCloneSharedAttribute(propertySymbol);
      if (!shared && HasIgnoreAttribute(propertySymbol))
      {
        continue;
      }

      Location? location = propertySymbol.Locations.FirstOrDefault(candidateLocation => candidateLocation.IsInSource);
      CloneMember memberCloneMember = new(propertySymbol.Type, propertySymbol.OriginalDefinition.Type, $"<{propertySymbol.Name}>k__BackingField", declaringTypeNamedTypeSymbol, location);
      if (!AppendMember(slot, namedTypeSymbol, lines, memberCloneMember, shared, ref copied))
      {
        return copied;
      }
    }

    return copied;
  }

  private bool AppendMember(Slot slot, INamedTypeSymbol namedTypeSymbol, List<string> lines, CloneMember cloneMember, bool shared, ref bool copied) =>
    shared
      ? TryAppendSharedMember(slot, namedTypeSymbol, lines, cloneMember, ref copied)
      : TryAppendMember(slot, namedTypeSymbol, lines, cloneMember, ref copied);

  private bool TryAppendMember(Slot slot, INamedTypeSymbol namedTypeSymbol, List<string> lines, CloneMember cloneMember, ref bool copied)
  {
    Location? location = cloneMember.Location is { IsInSource: true } ? cloneMember.Location : SourceLocation(namedTypeSymbol);
    Slot fieldSlot = Build(cloneMember.TypeSymbol);
    slot.Dependencies.Add(fieldSlot);
    if (fieldSlot.KindSlotKind == SlotKind.Error)
    {
      Fail(slot, $"member '{DisplayMemberName(cloneMember.FieldName)}' of type '{cloneMember.TypeSymbol.ToDisplayString()}' cannot be cloned ({fieldSlot.Detail})", location, fieldSlot, member: true);
      return false;
    }

    if (namedTypeSymbol.IsValueType && fieldSlot.KindSlotKind == SlotKind.Share)
    {
      return true;
    }

    string? accessor = FieldAccessor(cloneMember.NamedTypeSymbol, cloneMember.FieldName, cloneMember.DefinitionTypeTypeSymbol, out string? problem);
    if (accessor is null)
    {
      Fail(slot, $"member '{DisplayMemberName(cloneMember.FieldName)}' cannot be written ({problem})", location, member: true);
      return false;
    }

    string read = namedTypeSymbol.IsValueType ? $"{accessor}(ref source)" : $"{accessor}(source)";
    string write = namedTypeSymbol.IsValueType ? $"{accessor}(ref clone)" : $"{accessor}(clone)";
    lines.Add($"{write} = {CopyExpression(fieldSlot, read)};");
    copied = true;
    return true;
  }

  private bool TryAppendSharedMember(Slot slot, INamedTypeSymbol namedTypeSymbol, List<string> lines, CloneMember cloneMember, ref bool copied)
  {
    Location? location = cloneMember.Location is { IsInSource: true } ? cloneMember.Location : SourceLocation(namedTypeSymbol);
    string? accessor = FieldAccessor(cloneMember.NamedTypeSymbol, cloneMember.FieldName, cloneMember.DefinitionTypeTypeSymbol, out string? problem);
    if (accessor is null)
    {
      Fail(slot, $"member '{DisplayMemberName(cloneMember.FieldName)}' cannot be written ({problem})", location, member: true);
      return false;
    }

    string read = namedTypeSymbol.IsValueType ? $"{accessor}(ref source)" : $"{accessor}(source)";
    string write = namedTypeSymbol.IsValueType ? $"{accessor}(ref clone)" : $"{accessor}(clone)";
    lines.Add($"{write} = {read};");
    copied = true;
    return true;
  }

  private static string DisplayMemberName(string fieldName)
  {
    int end = fieldName.IndexOf('>');
    return fieldName.Length > 0 && fieldName[0] == '<' && end > 1 ? fieldName.Substring(1, end - 1) : fieldName;
  }

}
