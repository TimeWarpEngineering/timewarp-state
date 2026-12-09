#region Purpose
// Classifies arrays, ICloneable, nullable values, KeyValuePair, ValueTuple, and StringBuilder.
#endregion

#region Design
// Arrays copy elementwise and remember the clone in the map. ICloneable calls Clone and casts back to the declared type, so it is never wrapped in a runtime-type dispatch. A ValueTuple whose elements are all shared is itself shared.

// new T[n] for a jagged element type T = U[] must be written new U[n][], not new U[][n].
// ICloneable.Clone() is the type's own virtual dispatch, so the slot is never wrapped for the runtime type, and the
// result is cast to the declared type: Clone() may return the base type for a subclass that does not override it.
// ValueTuple fields are public and mutable, so they are assigned directly; no accessor is needed.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private void ClassifyArray(Slot slot, IArrayTypeSymbol arrayTypeSymbol)
  {
    Slot elementSlot = Build(arrayTypeSymbol.ElementType);
    slot.Dependencies.Add(elementSlot);
    if (elementSlot.KindSlotKind == SlotKind.Error)
    {
      Fail(slot, $"array element '{arrayTypeSymbol.ElementType.ToDisplayString()}' cannot be cloned", LocationOf(arrayTypeSymbol), elementSlot);
      return;
    }

    slot.KindSlotKind = SlotKind.Clone;
    string arrayName = arrayTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    int rank = arrayTypeSymbol.Rank;
    List<string> lines = [];
    lines.Add($"if (map.TryGet(source, out {arrayName}? existing))");
    lines.Add("{");
    lines.Add("  return existing;");
    lines.Add("}");
    for (int dimension = 0; dimension < rank; dimension++)
    {
      lines.Add($"int length{dimension} = source.GetLength({dimension});");
    }

    string lengths = string.Join(", ", Enumerable.Range(0, rank).Select(dimension => $"length{dimension}"));
    lines.Add($"{arrayName} clone = {NewArrayExpression(arrayTypeSymbol, lengths)};");
    lines.Add("map.Add(source, clone);");
    if (elementSlot.KindSlotKind == SlotKind.Share)
    {
      lines.Add("global::System.Array.Copy(source, clone, source.Length);");
    }
    else
    {
      for (int dimension = 0; dimension < rank; dimension++)
      {
        lines.Add($"{new string(' ', dimension * 2)}for (int index{dimension} = 0; index{dimension} < length{dimension}; index{dimension}++)");
        lines.Add($"{new string(' ', dimension * 2)}{{");
      }

      string indexes = string.Join(", ", Enumerable.Range(0, rank).Select(dimension => $"index{dimension}"));
      string indent = new(' ', rank * 2);
      lines.Add($"{indent}clone[{indexes}] = {CopyExpression(elementSlot, $"source[{indexes}]")};");
      for (int dimension = rank - 1; dimension >= 0; dimension--)
      {
        lines.Add($"{new string(' ', dimension * 2)}}}");
      }
    }

    lines.Add("return clone;");
    slot.Statements = lines;
  }

  private static string NewArrayExpression(IArrayTypeSymbol arrayTypeSymbol, string lengths)
  {
    ITypeSymbol typeSymbol = arrayTypeSymbol.ElementType;
    StringBuilder stringBuilder = new();
    while (typeSymbol is IArrayTypeSymbol innerArrayTypeSymbol)
    {
      stringBuilder.Append('[').Append(new string(',', innerArrayTypeSymbol.Rank - 1)).Append(']');
      typeSymbol = innerArrayTypeSymbol.ElementType;
    }

    return $"new {typeSymbol.ToDisplayString(FormatSymbolDisplayFormat)}[{lengths}]{stringBuilder}";
  }

  private void ClassifyCloneable(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    slot.KindSlotKind = SlotKind.Clone;
    slot.IsCloneable = true;
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    if (namedTypeSymbol.IsValueType)
    {
      slot.Statements =
      [
        $"return ({name})((global::System.ICloneable)source).Clone();"
      ];
      return;
    }

    slot.Statements =
    [
      $"if (map.TryGet(source, out {name}? existing))",
      "{",
      "  return existing;",
      "}",
      "object? cloned = ((global::System.ICloneable)source).Clone();",
      "if (cloned is null)",
      "{",
      "  return null!;",
      "}",
      $"{name} clone = ({name})cloned;",
      "map.Add(source, clone);",
      "return clone;"
    ];
  }

  private void ClassifyNullable(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    Slot innerSlot = Build(namedTypeSymbol.TypeArguments[0]);
    slot.Dependencies.Add(innerSlot);
    if (innerSlot.KindSlotKind == SlotKind.Error)
    {
      Fail(slot, $"'{namedTypeSymbol.TypeArguments[0].ToDisplayString()}' cannot be cloned", LocationOf(namedTypeSymbol), innerSlot);
      return;
    }

    if (innerSlot.KindSlotKind == SlotKind.Share)
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements =
    [
      "if (!source.HasValue)",
      "{",
      "  return null;",
      "}",
      $"return {CopyExpression(innerSlot, "source.GetValueOrDefault()")};"
    ];
  }

  private void ClassifyKeyValuePair(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    Slot keySlot = Build(namedTypeSymbol.TypeArguments[0]);
    Slot valueSlot = Build(namedTypeSymbol.TypeArguments[1]);
    slot.Dependencies.Add(keySlot);
    slot.Dependencies.Add(valueSlot);
    if (keySlot.KindSlotKind == SlotKind.Error || valueSlot.KindSlotKind == SlotKind.Error)
    {
      Fail(slot, "a key or value cannot be cloned", LocationOf(namedTypeSymbol), keySlot.KindSlotKind == SlotKind.Error ? keySlot : valueSlot);
      return;
    }

    if (keySlot.KindSlotKind == SlotKind.Share && valueSlot.KindSlotKind == SlotKind.Share)
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements =
    [
      $"return new {namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat)}({CopyExpression(keySlot, "source.Key")}, {CopyExpression(valueSlot, "source.Value")});"
    ];
  }

  private bool IsValueTuple(INamedTypeSymbol namedTypeSymbol) => CatalogStateCloneTypeCatalog.IsValueTuple(namedTypeSymbol);

  private void ClassifyTuple(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    List<string> lines = [$"{namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat)} clone = source;"];
    for (int index = 0; index < namedTypeSymbol.TypeArguments.Length; index++)
    {
      string field = index == 7 ? "Rest" : $"Item{index + 1}";
      Slot itemSlot = Build(namedTypeSymbol.TypeArguments[index]);
      slot.Dependencies.Add(itemSlot);
      if (itemSlot.KindSlotKind == SlotKind.Error)
      {
        Fail(slot, $"tuple element {field} cannot be cloned", LocationOf(namedTypeSymbol), itemSlot);
        return;
      }

      if (itemSlot.KindSlotKind != SlotKind.Share)
      {
        lines.Add($"clone.{field} = {CopyExpression(itemSlot, $"source.{field}")};");
      }
    }

    if (lines.Count == 1)
    {
      slot.KindSlotKind = SlotKind.Share;
      return;
    }

    lines.Add("return clone;");
    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements = lines;
  }

  private static void ClassifyStringBuilder(Slot slot, INamedTypeSymbol namedTypeSymbol)
  {
    string name = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    slot.KindSlotKind = SlotKind.Clone;
    slot.Statements =
    [
      $"if (map.TryGet(source, out {name}? existing))",
      "{",
      "  return existing;",
      "}",
      $"{name} clone = new(source.ToString(), source.Capacity);",
      "map.Add(source, clone);",
      "return clone;"
    ];
  }

}
