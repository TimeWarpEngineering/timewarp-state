#region Purpose
// [CatalogAction] facts shared as linked source by the State generator (catalog entries, manifest) and the
// CatalogActionAnalyzer (TWS0004-TWS0008): placement, assembly visibility, the default catalog name, and the
// attribute's named arguments.
#endregion

#region Design
// Before task 142 the generator and the analyzer each had their own copy of the placement rule, the visibility walk
// and the default-name rule. They now share this one file. The analyzer project compiles it via
// <Compile Include ... Link>, so it must build in both assemblies: only Roslyn and BCL types, only the global usings
// both projects share, no generator-only types, internal visibility.
// Placement: the Action is named Action, nested in a type whose name ends in ActionSet and is longer than
// "ActionSet", nested in a type; none of the three is generic; every one is at least internal. The analyzer adds one
// rule of its own (the Action must be a class, TWS0004). The generator also asks ActionSetShape whether the
// State.Method can exist, so an entry is skipped where an executor would not compile.
// ReadAttribute mirrors the CatalogActionAttribute properties: Description, Name, DisplayName, Permissions,
// Visibility (default Human = 1).

// Default catalog name: <StateWithoutSuffix>.<ActionSetWithoutSuffix>.
// The catalog name: the attribute's Name when set, otherwise the default name.
#endregion

namespace TimeWarp.State.Facts;

internal sealed class CatalogActionAttributeFacts
{
  public string Description { get; set; } = string.Empty;
  public string? Name { get; set; }
  public string? DisplayName { get; set; }
  public bool HasDisplayName { get; set; }
  public List<string> Permissions { get; } = [];
  public int Visibility { get; set; } = 1;
}

internal static class CatalogActionFacts
{
  public const string AttributeMetadataName = "TimeWarp.State.CatalogActionAttribute";

  public static bool TryGetPlacement(INamedTypeSymbol namedTypeSymbol, out INamedTypeSymbol actionSetNamedTypeSymbol, out INamedTypeSymbol stateNamedTypeSymbol)
  {
    actionSetNamedTypeSymbol = null!;
    stateNamedTypeSymbol = null!;
    if (namedTypeSymbol.Name != "Action") return false;
    if (namedTypeSymbol.ContainingType is not { } containingSetNamedTypeSymbol) return false;
    if (!containingSetNamedTypeSymbol.Name.EndsWith("ActionSet", StringComparison.Ordinal) || containingSetNamedTypeSymbol.Name == "ActionSet") return false;
    if (containingSetNamedTypeSymbol.ContainingType is not { } containingStateNamedTypeSymbol) return false;
    if (containingStateNamedTypeSymbol.IsGenericType || containingSetNamedTypeSymbol.IsGenericType || namedTypeSymbol.IsGenericType) return false;
    if (!IsVisibleInAssembly(namedTypeSymbol)) return false;

    actionSetNamedTypeSymbol = containingSetNamedTypeSymbol;
    stateNamedTypeSymbol = containingStateNamedTypeSymbol;
    return true;
  }

  public static bool IsVisibleInAssembly(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      switch (currentNamedTypeSymbol.DeclaredAccessibility)
      {
        case Accessibility.Public:
        case Accessibility.Internal:
        case Accessibility.ProtectedOrInternal:
          continue;
        default:
          return false;
      }
    }

    return true;
  }

  public static string GetDefaultName(string stateName, string actionSetName)
  {
    string state = stateName.EndsWith("State", StringComparison.Ordinal) && stateName.Length > "State".Length
      ? stateName.Substring(0, stateName.Length - "State".Length)
      : stateName;
    string actionSet = actionSetName.Substring(0, actionSetName.Length - "ActionSet".Length);
    return $"{state}.{actionSet}";
  }

  public static AttributeData? FindAttribute(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol catalogActionNamedTypeSymbol) =>
    namedTypeSymbol.GetAttributes().FirstOrDefault(attributeData => SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, catalogActionNamedTypeSymbol));

  public static CatalogActionAttributeFacts ReadAttribute(AttributeData attributeData)
  {
    CatalogActionAttributeFacts catalogActionAttributeFacts = new();
    foreach (KeyValuePair<string, TypedConstant> keyValuePair in attributeData.NamedArguments)
    {
      switch (keyValuePair.Key)
      {
        case "Description":
          catalogActionAttributeFacts.Description = keyValuePair.Value.Value as string ?? string.Empty;
          break;
        case "Name":
          catalogActionAttributeFacts.Name = keyValuePair.Value.Value as string;
          break;
        case "DisplayName":
          catalogActionAttributeFacts.HasDisplayName = keyValuePair.Value.Kind != TypedConstantKind.Error;
          catalogActionAttributeFacts.DisplayName = keyValuePair.Value.Value as string;
          break;
        case "Permissions":
          if (!keyValuePair.Value.IsNull)
            catalogActionAttributeFacts.Permissions.AddRange(keyValuePair.Value.Values.Select(typedConstant => typedConstant.Value as string ?? string.Empty));
          break;
        case "Visibility":
          if (keyValuePair.Value.Value is int value) catalogActionAttributeFacts.Visibility = value;
          break;
      }
    }

    return catalogActionAttributeFacts;
  }

  public static string GetName(CatalogActionAttributeFacts catalogActionAttributeFacts, INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol actionSetNamedTypeSymbol) =>
    string.IsNullOrWhiteSpace(catalogActionAttributeFacts.Name) ? GetDefaultName(namedTypeSymbol.Name, actionSetNamedTypeSymbol.Name) : catalogActionAttributeFacts.Name!;
}
