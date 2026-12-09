#region Purpose
// Matches a type to a BCL collection kind and reads its element types.
#endregion

#region Design
// Interface and concrete tables live on StateCloneTypeCatalog, so matching compares symbols instead of calling GetTypeByMetadataName. Element and dictionary type arguments share one interface lookup.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private bool TryElementType(INamedTypeSymbol namedTypeSymbol, out ITypeSymbol? typeSymbol)
  {
    if (Implemented(namedTypeSymbol, CatalogStateCloneTypeCatalog.EnumerableNamedTypeSymbol) is { } implementedNamedTypeSymbol)
    {
      typeSymbol = implementedNamedTypeSymbol.TypeArguments[0];
      return true;
    }

    typeSymbol = null;
    return false;
  }

  private bool TryDictionaryArguments(INamedTypeSymbol namedTypeSymbol, out ITypeSymbol? typeSymbol, out ITypeSymbol? valueTypeSymbol)
  {
    INamedTypeSymbol? implementedNamedTypeSymbol = Implemented(namedTypeSymbol, CatalogStateCloneTypeCatalog.DictionaryNamedTypeSymbol) ?? Implemented(namedTypeSymbol, CatalogStateCloneTypeCatalog.ReadOnlyDictionaryNamedTypeSymbol);
    if (implementedNamedTypeSymbol is not null)
    {
      typeSymbol = implementedNamedTypeSymbol.TypeArguments[0];
      valueTypeSymbol = implementedNamedTypeSymbol.TypeArguments[1];
      return true;
    }

    typeSymbol = null;
    valueTypeSymbol = null;
    return false;
  }

  private static INamedTypeSymbol? Implemented(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol? definitionNamedTypeSymbol)
  {
    if (definitionNamedTypeSymbol is null)
    {
      return null;
    }

    if (SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition, definitionNamedTypeSymbol))
    {
      return namedTypeSymbol;
    }

    foreach (INamedTypeSymbol candidateNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (SymbolEqualityComparer.Default.Equals(candidateNamedTypeSymbol.OriginalDefinition, definitionNamedTypeSymbol))
      {
        return candidateNamedTypeSymbol;
      }
    }

    return null;
  }

  private INamedTypeSymbol? CollectionDefinition(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (MatchConcrete(currentNamedTypeSymbol) != CollectionKind.None)
      {
        return currentNamedTypeSymbol.OriginalDefinition;
      }
    }

    return null;
  }

  private CollectionKind CollectionKindOf(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.TypeKind == TypeKind.Interface)
    {
      return MatchInterface(namedTypeSymbol);
    }

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      CollectionKind collectionKind = MatchConcrete(currentNamedTypeSymbol);
      if (collectionKind != CollectionKind.None)
      {
        return collectionKind;
      }
    }

    return CollectionKind.None;
  }

  private CollectionKind MatchInterface(INamedTypeSymbol namedTypeSymbol)
  {
    foreach ((INamedTypeSymbol? definitionNamedTypeSymbol, CollectionKind collectionKind) in CatalogStateCloneTypeCatalog.InterfaceKinds)
    {
      if (definitionNamedTypeSymbol is not null && SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition, definitionNamedTypeSymbol))
      {
        return collectionKind;
      }
    }

    return CollectionKind.None;
  }

  private CollectionKind MatchConcrete(INamedTypeSymbol namedTypeSymbol)
  {
    foreach ((INamedTypeSymbol? definitionNamedTypeSymbol, CollectionKind collectionKind, string _) in CatalogStateCloneTypeCatalog.ConcreteKinds)
    {
      if (definitionNamedTypeSymbol is not null && SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition, definitionNamedTypeSymbol))
      {
        return collectionKind;
      }
    }

    return CollectionKind.None;
  }

  private string DefinitionName(CollectionKind collectionKind)
  {
    foreach ((INamedTypeSymbol? _, CollectionKind entryKindCollectionKind, string metadataName) in CatalogStateCloneTypeCatalog.ConcreteKinds)
    {
      if (entryKindCollectionKind == collectionKind)
      {
        return metadataName;
      }
    }

    return string.Empty;
  }

  private bool SymbolEquals(INamedTypeSymbol namedTypeSymbol, string metadataName) =>
    CatalogStateCloneTypeCatalog.SymbolEquals(namedTypeSymbol, metadataName);
}
