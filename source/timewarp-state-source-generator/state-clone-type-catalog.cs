#region Purpose
// Resolves planner metadata names once per compilation.
#endregion

#region Design
// GetTypeByMetadataName walks referenced assemblies. Collection and assignable-type tables resolve each name
// at construction and compare those symbols. Cross-assembly checks walk Name and ContainingNamespace instead.
// Namespace symbols belong to one module, so equality against Thread's namespace misses CancellationTokenSource
// in the reference pack. A null or polyfill result from GetTypeByMetadataName would also miss ICloneable,
// ReferenceAssemblyAttribute, and the shared BCL names. An empty metadata name does not call GetTypeByMetadataName.

// IsTupleType is the named-element form, such as (string Name, Item It). TupleUnderlyingType
// is the System.ValueTuple`N the planner already normalizes away before classification.
// Non-generic metadata names only. Generic definitions carry an arity the plain name does not.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed class StateCloneTypeCatalog
{
  private static readonly string[] SharedMetadataNames =
  [
    "System.DateTimeOffset",
    "System.TimeSpan",
    "System.DateOnly",
    "System.TimeOnly",
    "System.Guid",
    "System.Half",
    "System.Int128",
    "System.UInt128",
    "System.Uri",
    "System.Version",
    "System.DBNull",
    "System.TimeZoneInfo",
    "System.Numerics.BigInteger"
  ];

  private readonly Dictionary<string, INamedTypeSymbol?> ByMetadataName = new(StringComparer.Ordinal);
  private readonly Compilation Compilation;

  public StateCloneTypeCatalog(Compilation compilation)
  {
    Compilation = compilation;
    NamedTypeSymbol = Resolve("TimeWarp.State.State`1");
    JsonIgnoreConditionNamedTypeSymbol = Resolve("System.Text.Json.Serialization.JsonIgnoreCondition");
    NotTestNamedTypeSymbol = Resolve("TimeWarp.Fixie.NotTest");
    NotTestAttributeNamedTypeSymbol = Resolve("TimeWarp.Fixie.NotTestAttribute");

    AssignableTypes =
    [
      Resolve("System.Delegate"),
      Resolve("System.Reflection.MemberInfo"),
      Resolve("System.Reflection.Assembly"),
      Resolve("System.Reflection.Module"),
      Resolve("System.Reflection.ParameterInfo"),
      Resolve("System.Globalization.CultureInfo"),
      Resolve("System.Text.RegularExpressions.Regex"),
      Resolve("System.Text.Encoding"),
      Resolve("System.IServiceProvider")
    ];

    NonGenericEqualityComparerNamedTypeSymbol = Resolve("System.Collections.IEqualityComparer");
    NonGenericComparerNamedTypeSymbol = Resolve("System.Collections.IComparer");
    GenericEqualityComparerNamedTypeSymbol = Resolve("System.Collections.Generic.IEqualityComparer`1");
    GenericComparerNamedTypeSymbol = Resolve("System.Collections.Generic.IComparer`1");
    EnumerableNamedTypeSymbol = Resolve("System.Collections.Generic.IEnumerable`1");
    DictionaryNamedTypeSymbol = Resolve("System.Collections.Generic.IDictionary`2");
    ReadOnlyDictionaryNamedTypeSymbol = Resolve("System.Collections.Generic.IReadOnlyDictionary`2");

    InterfaceKinds = BuildInterfaceKinds();
    ConcreteKinds = BuildConcreteKinds();
  }

  public INamedTypeSymbol? NamedTypeSymbol { get; }
  public INamedTypeSymbol? JsonIgnoreConditionNamedTypeSymbol { get; }
  public INamedTypeSymbol? NotTestNamedTypeSymbol { get; }
  public INamedTypeSymbol? NotTestAttributeNamedTypeSymbol { get; }
  public INamedTypeSymbol? NonGenericEqualityComparerNamedTypeSymbol { get; }
  public INamedTypeSymbol? NonGenericComparerNamedTypeSymbol { get; }
  public INamedTypeSymbol? GenericEqualityComparerNamedTypeSymbol { get; }
  public INamedTypeSymbol? GenericComparerNamedTypeSymbol { get; }
  public INamedTypeSymbol? EnumerableNamedTypeSymbol { get; }
  public INamedTypeSymbol? DictionaryNamedTypeSymbol { get; }
  public INamedTypeSymbol? ReadOnlyDictionaryNamedTypeSymbol { get; }
  public INamedTypeSymbol?[] AssignableTypes { get; }
  public (INamedTypeSymbol? Definition, CollectionKind Kind)[] InterfaceKinds { get; }
  public (INamedTypeSymbol? Definition, CollectionKind Kind, string MetadataName)[] ConcreteKinds { get; }

  public INamedTypeSymbol? Resolve(string metadataName)
  {
    if (string.IsNullOrEmpty(metadataName))
    {
      return null;
    }

    if (ByMetadataName.TryGetValue(metadataName, out INamedTypeSymbol? namedTypeSymbol))
    {
      return namedTypeSymbol;
    }

    INamedTypeSymbol? symbolNamedTypeSymbol = Compilation.GetTypeByMetadataName(metadataName);
    ByMetadataName.Add(metadataName, symbolNamedTypeSymbol);
    return symbolNamedTypeSymbol;
  }

  public bool SymbolEquals(INamedTypeSymbol namedTypeSymbol, string metadataName)
  {
    if (string.IsNullOrEmpty(metadataName))
    {
      return false;
    }

    INamedTypeSymbol? definitionNamedTypeSymbol = Resolve(metadataName);
    return definitionNamedTypeSymbol is not null && SymbolEqualityComparer.Default.Equals(namedTypeSymbol, definitionNamedTypeSymbol);
  }

  public bool IsSharedNamedType(ITypeSymbol typeSymbol)
  {
    foreach (string metadataName in SharedMetadataNames)
    {
      if (HasMetadataName(typeSymbol, metadataName))
      {
        return true;
      }
    }

    return false;
  }

  public static bool HasReferenceAssemblyAttribute(IAssemblySymbol assemblySymbol)
  {
    foreach (AttributeData attributeData in assemblySymbol.GetAttributes())
    {
      if (attributeData.AttributeClass is { } namedTypeSymbol
          && HasMetadataName(namedTypeSymbol, "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
      {
        return true;
      }
    }

    return false;
  }

  public bool ImplementsICloneable(ITypeSymbol typeSymbol)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in typeSymbol.AllInterfaces)
    {
      if (HasMetadataName(namedTypeSymbol, "System.ICloneable")
          || HasMetadataName(namedTypeSymbol.OriginalDefinition, "System.ICloneable"))
      {
        return true;
      }
    }

    return false;
  }

  public bool IsValueTuple(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.IsTupleType)
    {
      return true;
    }

    return namedTypeSymbol.IsValueType
      && namedTypeSymbol.Arity > 0
      && namedTypeSymbol.Name == "ValueTuple"
      && InNamespace(namedTypeSymbol.ContainingNamespace, "System");
  }

  public bool InThreadingNamespace(ITypeSymbol typeSymbol) =>
    InNamespace(typeSymbol.ContainingNamespace, "System.Threading")
    || InNamespace(typeSymbol.ContainingNamespace, "System.Threading.Tasks");

  public static bool HasMetadataName(ITypeSymbol typeSymbol, string metadataName)
  {
    if (string.IsNullOrEmpty(metadataName))
    {
      return false;
    }

    int dot = metadataName.LastIndexOf('.');
    string name = dot < 0 ? metadataName : metadataName.Substring(dot + 1);
    if (typeSymbol.Name != name || typeSymbol is INamedTypeSymbol { Arity: > 0 })
    {
      return false;
    }

    string dottedNamespace = dot < 0 ? string.Empty : metadataName.Substring(0, dot);
    return InNamespace(typeSymbol.ContainingNamespace, dottedNamespace);
  }

  public static bool InNamespace(INamespaceSymbol? namespaceSymbol, string dottedNamespace)
  {
    if (namespaceSymbol is null)
    {
      return false;
    }

    if (dottedNamespace.Length == 0)
    {
      return namespaceSymbol.IsGlobalNamespace;
    }

    int end = dottedNamespace.Length;
    INamespaceSymbol currentNamespaceSymbol = namespaceSymbol;
    while (end > 0)
    {
      if (currentNamespaceSymbol.IsGlobalNamespace)
      {
        return false;
      }

      int start = dottedNamespace.LastIndexOf('.', end - 1);
      int segmentStart = start + 1;
      if (!currentNamespaceSymbol.Name.AsSpan().Equals(dottedNamespace.AsSpan(segmentStart, end - segmentStart), StringComparison.Ordinal))
      {
        return false;
      }

      end = start;
      currentNamespaceSymbol = currentNamespaceSymbol.ContainingNamespace;
    }

    return currentNamespaceSymbol.IsGlobalNamespace;
  }

  private (INamedTypeSymbol? Definition, CollectionKind Kind)[] BuildInterfaceKinds() =>
  [
    (Resolve("System.Collections.Generic.IDictionary`2"), CollectionKind.DictionaryInterface),
    (Resolve("System.Collections.Generic.IReadOnlyDictionary`2"), CollectionKind.DictionaryInterface),
    (Resolve("System.Collections.Generic.IList`1"), CollectionKind.EnumerableInterface),
    (Resolve("System.Collections.Generic.ICollection`1"), CollectionKind.EnumerableInterface),
    (Resolve("System.Collections.Generic.IReadOnlyList`1"), CollectionKind.EnumerableInterface),
    (Resolve("System.Collections.Generic.IReadOnlyCollection`1"), CollectionKind.EnumerableInterface),
    (Resolve("System.Collections.Generic.IEnumerable`1"), CollectionKind.EnumerableInterface),
    (Resolve("System.Collections.Generic.ISet`1"), CollectionKind.EnumerableInterface),
    (Resolve("System.Collections.Generic.IReadOnlySet`1"), CollectionKind.EnumerableInterface)
  ];

  private (INamedTypeSymbol? Definition, CollectionKind Kind, string MetadataName)[] BuildConcreteKinds() =>
  [
    Entry("System.Collections.Generic.List`1", CollectionKind.List),
    Entry("System.Collections.Generic.Dictionary`2", CollectionKind.Dictionary),
    Entry("System.Collections.Generic.HashSet`1", CollectionKind.HashSet),
    Entry("System.Collections.Generic.SortedSet`1", CollectionKind.SortedSet),
    Entry("System.Collections.Generic.SortedDictionary`2", CollectionKind.SortedDictionary),
    Entry("System.Collections.Generic.SortedList`2", CollectionKind.SortedList),
    Entry("System.Collections.Generic.LinkedList`1", CollectionKind.LinkedList),
    Entry("System.Collections.Generic.Stack`1", CollectionKind.Stack),
    Entry("System.Collections.Generic.Queue`1", CollectionKind.Queue),
    Entry("System.Collections.Concurrent.ConcurrentDictionary`2", CollectionKind.ConcurrentDictionary),
    Entry("System.Collections.ObjectModel.ObservableCollection`1", CollectionKind.ObservableCollection),
    Entry("System.Collections.ObjectModel.Collection`1", CollectionKind.Collection),
    Entry("System.Collections.ObjectModel.ReadOnlyCollection`1", CollectionKind.ReadOnlyCollection),
    Entry("System.Collections.ObjectModel.ReadOnlyDictionary`2", CollectionKind.ReadOnlyDictionary),
    Entry("System.Collections.Immutable.ImmutableArray`1", CollectionKind.ImmutableArray),
    Entry("System.Collections.Immutable.ImmutableList`1", CollectionKind.ImmutableList),
    Entry("System.Collections.Immutable.ImmutableDictionary`2", CollectionKind.ImmutableDictionary),
    Entry("System.Collections.Immutable.ImmutableSortedDictionary`2", CollectionKind.ImmutableSortedDictionary),
    Entry("System.Collections.Immutable.ImmutableHashSet`1", CollectionKind.ImmutableHashSet),
    Entry("System.Collections.Immutable.ImmutableSortedSet`1", CollectionKind.ImmutableSortedSet),
    Entry("System.Collections.Immutable.ImmutableQueue`1", CollectionKind.ImmutableQueue),
    Entry("System.Collections.Immutable.ImmutableStack`1", CollectionKind.ImmutableStack),
    Entry("System.Collections.Frozen.FrozenDictionary`2", CollectionKind.FrozenDictionary),
    Entry("System.Collections.Frozen.FrozenSet`1", CollectionKind.FrozenSet)
  ];

  private (INamedTypeSymbol? Definition, CollectionKind Kind, string MetadataName) Entry(string metadataName, CollectionKind collectionKind) =>
    (Resolve(metadataName), collectionKind, metadataName);
}
