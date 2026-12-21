#region Purpose
// Symbol predicates the planner shares: naming, attributes, and shared types.
#endregion

#region Design
// Metadata names go through StateCloneTypeCatalog, which resolves each name once per compilation.
// Shared BCL names and the threading namespaces match by name and namespace structure. Collection kind matching lives in its own partial.

// A file-local type is visible only in its own file, never in the generated one.
// private protected is visible only to the container and its derived types. The generated file is neither.
// protected internal is visible to the rest of this assembly, so it stays in the assembly check below.
// Reference assemblies keep EqualityContract as a compiler-generated get-only property with no backing field.
// Copying <EqualityContract>k__BackingField throws at run time. A source compilation marks the same property
// implicit, which IsAutoProperty already rejects.
// Implicit fields are auto-property and field-like event backing fields. DeepCloner copies those.
// Ignore attributes on the associated property or event still drop the field in IsIgnored.
// Metadata assemblies omit those fields from GetMembers; EnumerateAutoProperties covers that case.
// Parameterless [JsonIgnore] and JsonIgnoreCondition.Always skip the member. WhenWritingNull, WhenWritingDefault
// and Never still clone: those conditions only affect the serializer.
// Synchronization primitives, timers, tasks, cancellation tokens and sources are identity-bound.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{
  private bool CanName(ISymbol symbol)
  {
    for (ISymbol? currentSymbol = symbol; currentSymbol is not null and not INamespaceSymbol; currentSymbol = currentSymbol.ContainingSymbol)
    {
      if (currentSymbol is INamedTypeSymbol { IsFileLocal: true })
      {
        return false;
      }

      if (currentSymbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal)
      {
        return false;
      }

      if (currentSymbol.DeclaredAccessibility is Accessibility.Internal or Accessibility.ProtectedOrInternal
          && !SymbolEqualityComparer.Default.Equals(currentSymbol.ContainingAssembly, Compilation.Assembly))
      {
        return false;
      }
    }

    return true;
  }

  private bool CanNameDeep(ITypeSymbol typeSymbol) =>
    typeSymbol switch
    {
      ITypeParameterSymbol => true,
      IArrayTypeSymbol arrayTypeSymbol => CanNameDeep(arrayTypeSymbol.ElementType),
      IPointerTypeSymbol pointerTypeSymbol => CanNameDeep(pointerTypeSymbol.PointedAtType),
      INamedTypeSymbol namedTypeSymbol => CanName(namedTypeSymbol) && AllTypeArguments(namedTypeSymbol).All(CanNameDeep),
      _ => CanName(typeSymbol)
    };

  private IEnumerable<(IPropertySymbol Property, INamedTypeSymbol DeclaringType)> EnumerateAutoProperties(
    INamedTypeSymbol namedTypeSymbol,
    INamedTypeSymbol? stopBeforeNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol currentNamedTypeSymbol in EnumerateHierarchy(namedTypeSymbol, stopBeforeNamedTypeSymbol))
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (IsAutoProperty(propertySymbol))
        {
          yield return (propertySymbol, currentNamedTypeSymbol);
        }
      }
    }
  }

  private static bool IsAutoProperty(IPropertySymbol propertySymbol)
  {
    if (propertySymbol.IsStatic || propertySymbol.Parameters.Length > 0 || propertySymbol.IsImplicitlyDeclared || IsSynthesizedEqualityContract(propertySymbol))
    {
      return false;
    }

    return HasCompilerGenerated(propertySymbol.GetMethod) || HasCompilerGenerated(propertySymbol.SetMethod);
  }

  private static bool IsSynthesizedEqualityContract(IPropertySymbol propertySymbol) =>
    propertySymbol.Name == "EqualityContract"
    && propertySymbol.ContainingType.IsRecord
    && propertySymbol.SetMethod is null
    && propertySymbol.DeclaredAccessibility is Accessibility.Protected or Accessibility.Private
    && propertySymbol.Type.ToDisplayString() == "System.Type"
    && (propertySymbol.IsImplicitlyDeclared || HasCompilerGenerated(propertySymbol.GetMethod));

  private static bool HasCompilerGenerated(IMethodSymbol? methodSymbol) =>
    methodSymbol?.GetAttributes().Any(attributeData => attributeData.AttributeClass?.Name == "CompilerGeneratedAttribute") == true;

  private static IEnumerable<INamedTypeSymbol> EnumerateHierarchy(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol? stopBeforeNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType); currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (stopBeforeNamedTypeSymbol is not null && SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol.OriginalDefinition, stopBeforeNamedTypeSymbol))
      {
        yield break;
      }

      yield return currentNamedTypeSymbol;
    }
  }

  private IEnumerable<IFieldSymbol> EnumerateFields(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol? stopBeforeNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol currentNamedTypeSymbol in EnumerateHierarchy(namedTypeSymbol, stopBeforeNamedTypeSymbol))
    {
      foreach (ISymbol symbol in currentNamedTypeSymbol.GetMembers())
      {
        if (symbol is IFieldSymbol fieldSymbol && !fieldSymbol.IsStatic && !fieldSymbol.IsConst)
        {
          yield return fieldSymbol;
        }
      }
    }
  }

  private bool IsIgnored(IFieldSymbol fieldSymbol)
  {
    if (HasIgnoreAttribute(fieldSymbol))
    {
      return true;
    }

    return fieldSymbol.AssociatedSymbol is not null && HasIgnoreAttribute(fieldSymbol.AssociatedSymbol);
  }

  private static bool IsCloneShared(IFieldSymbol fieldSymbol)
  {
    if (HasCloneSharedAttribute(fieldSymbol))
    {
      return true;
    }

    return fieldSymbol.AssociatedSymbol is not null && HasCloneSharedAttribute(fieldSymbol.AssociatedSymbol);
  }

  private bool HasIgnoreAttribute(ISymbol symbol)
  {
    foreach (AttributeData attributeData in symbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name is "IgnoreDataMemberAttribute" or "NonSerializedAttribute")
      {
        return true;
      }

      if (attributeData.AttributeClass?.Name is "JsonIgnoreAttribute" && JsonIgnoreSkipsMember(attributeData))
      {
        return true;
      }
    }

    return false;
  }

  private bool JsonIgnoreSkipsMember(AttributeData attributeData)
  {
    int? condition = null;
    foreach (KeyValuePair<string, TypedConstant> keyValuePair in attributeData.NamedArguments)
    {
      if (keyValuePair.Key == "Condition" && keyValuePair.Value.Value is int namedValue)
      {
        condition = namedValue;
      }
    }

    if (condition is null && attributeData.ConstructorArguments.Length == 1 && attributeData.ConstructorArguments[0].Value is int constructorValue)
    {
      condition = constructorValue;
    }

    if (condition is null)
    {
      return true;
    }

    return condition.Value == JsonIgnoreAlwaysValue();
  }

  private int JsonIgnoreAlwaysValue()
  {
    if (!JsonIgnoreAlwaysResolved)
    {
      JsonIgnoreAlwaysResolved = true;
      INamedTypeSymbol? namedTypeSymbol = CatalogStateCloneTypeCatalog.JsonIgnoreConditionNamedTypeSymbol;
      IFieldSymbol? fieldSymbol = namedTypeSymbol?.GetMembers("Always").OfType<IFieldSymbol>().FirstOrDefault();
      if (fieldSymbol?.HasConstantValue == true && fieldSymbol.ConstantValue is int value)
      {
        JsonIgnoreAlways = value;
      }
    }

    return JsonIgnoreAlways ?? 1;
  }

  private static bool HasCloneSharedAttribute(ISymbol symbol)
  {
    foreach (AttributeData attributeData in symbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name is "CloneShared" or "CloneSharedAttribute")
      {
        return true;
      }
    }

    return false;
  }

  private bool IsShared(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } namedTypeSymbol)
    {
      return IsShared(namedTypeSymbol.TypeArguments[0]);
    }

    if (typeSymbol.TypeKind is TypeKind.Enum or TypeKind.Delegate)
    {
      return true;
    }

    if (typeSymbol.SpecialType is SpecialType.System_Boolean
        or SpecialType.System_Byte
        or SpecialType.System_SByte
        or SpecialType.System_Int16
        or SpecialType.System_UInt16
        or SpecialType.System_Int32
        or SpecialType.System_UInt32
        or SpecialType.System_Int64
        or SpecialType.System_UInt64
        or SpecialType.System_Single
        or SpecialType.System_Double
        or SpecialType.System_Char
        or SpecialType.System_String
        or SpecialType.System_Decimal
        or SpecialType.System_DateTime
        or SpecialType.System_IntPtr
        or SpecialType.System_UIntPtr)
    {
      return true;
    }

    if (CatalogStateCloneTypeCatalog.IsSharedNamedType(typeSymbol))
    {
      return true;
    }

    foreach (INamedTypeSymbol? assignableNamedTypeSymbol in CatalogStateCloneTypeCatalog.AssignableTypes)
    {
      if (assignableNamedTypeSymbol is not null && AssignableTo(typeSymbol, assignableNamedTypeSymbol))
      {
        return true;
      }
    }

    if (CatalogStateCloneTypeCatalog.InThreadingNamespace(typeSymbol))
    {
      return true;
    }

    return IsComparer(typeSymbol);
  }

  private bool IsComparer(ITypeSymbol typeSymbol)
  {
    if (typeSymbol.IsValueType)
    {
      return false;
    }

    if (AssignableTo(typeSymbol, CatalogStateCloneTypeCatalog.NonGenericEqualityComparerNamedTypeSymbol) || AssignableTo(typeSymbol, CatalogStateCloneTypeCatalog.NonGenericComparerNamedTypeSymbol))
    {
      return true;
    }

    if (typeSymbol is INamedTypeSymbol namedTypeSymbol)
    {
      if (SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition, CatalogStateCloneTypeCatalog.GenericEqualityComparerNamedTypeSymbol)
          || SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition, CatalogStateCloneTypeCatalog.GenericComparerNamedTypeSymbol))
      {
        return true;
      }
    }

    foreach (INamedTypeSymbol implementedNamedTypeSymbol in typeSymbol.AllInterfaces)
    {
      if (SymbolEqualityComparer.Default.Equals(implementedNamedTypeSymbol.OriginalDefinition, CatalogStateCloneTypeCatalog.GenericEqualityComparerNamedTypeSymbol)
          || SymbolEqualityComparer.Default.Equals(implementedNamedTypeSymbol.OriginalDefinition, CatalogStateCloneTypeCatalog.GenericComparerNamedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  private bool AssignableTo(ITypeSymbol typeSymbol, string metadataName) =>
    AssignableTo(typeSymbol, CatalogStateCloneTypeCatalog.Resolve(metadataName));

  private static bool AssignableTo(ITypeSymbol typeSymbol, INamedTypeSymbol? namedTypeSymbol)
  {
    if (namedTypeSymbol is null)
    {
      return false;
    }

    if (SymbolEqualityComparer.Default.Equals(typeSymbol, namedTypeSymbol) || SymbolEqualityComparer.Default.Equals(typeSymbol.OriginalDefinition, namedTypeSymbol))
    {
      return true;
    }

    foreach (INamedTypeSymbol implementedNamedTypeSymbol in typeSymbol.AllInterfaces)
    {
      if (SymbolEqualityComparer.Default.Equals(implementedNamedTypeSymbol, namedTypeSymbol)
          || SymbolEqualityComparer.Default.Equals(implementedNamedTypeSymbol.OriginalDefinition, namedTypeSymbol))
      {
        return true;
      }
    }

    for (ITypeSymbol? currentTypeSymbol = typeSymbol.BaseType; currentTypeSymbol is not null; currentTypeSymbol = currentTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentTypeSymbol, namedTypeSymbol) || SymbolEqualityComparer.Default.Equals(currentTypeSymbol.OriginalDefinition, namedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  private bool IsState(INamedTypeSymbol namedTypeSymbol)
  {
    if (NamedTypeSymbol is null)
    {
      return false;
    }

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol.OriginalDefinition, NamedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  private bool ImplementsICloneable(ITypeSymbol typeSymbol) => CatalogStateCloneTypeCatalog.ImplementsICloneable(typeSymbol);

  private static bool HasGenerateClone(ITypeSymbol typeSymbol) =>
    typeSymbol.GetAttributes().Any(attributeData => attributeData.AttributeClass?.Name is "GenerateClone" or "GenerateCloneAttribute");

  private static string CopyExpression(Slot slot, string sourceExpression)
  {
    if (slot.KindSlotKind == SlotKind.Share)
    {
      return sourceExpression;
    }

    if (slot.IsValueType)
    {
      return $"{slot.MethodName}({sourceExpression}, map)";
    }

    return $"{sourceExpression} is null ? null! : {slot.MethodName}({sourceExpression}, map)";
  }
}
