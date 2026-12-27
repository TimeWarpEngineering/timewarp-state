#region Purpose
// Describes how the planner recognizes and rebuilds each BCL collection.
#endregion

#region Design
// The concrete rows are in dispatch order. This order determines variable names before the depth sort.
// Interface rows select a materializing fallback. ReadOnlyDictionary clones its backing store without inserting items.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed class CollectionKind(
  string metadataName,
  bool dictionary,
  bool immutable,
  string? comparer,
  CollectionKind.Creation creation,
  string? addMethod)
{
  public const string ListName = "System.Collections.Generic.List`1";
  public const string DictionaryName = "System.Collections.Generic.Dictionary`2";
  public const string HashSetName = "System.Collections.Generic.HashSet`1";

  public enum Creation
  {
    Mutable,
    Capacity,
    List,
    Stack,
    ConcurrentDictionary,
    ReadOnlyCollection,
    ReadOnlyDictionary,
    Builder,
    ImmutableArray,
    ImmutableQueue,
    ImmutableStack,
    FrozenDictionary,
    FrozenSet,
    Interface,
    SetInterface
  }

  public static readonly ImmutableArray<CollectionKind> All =
  [
    new(ListName, dictionary: false, immutable: false, null, Creation.List, "Add"),
    new(HashSetName, dictionary: false, immutable: false, "source.Comparer", Creation.Mutable, "Add"),
    new("System.Collections.Generic.SortedSet`1", dictionary: false, immutable: false, "source.Comparer", Creation.Mutable, "Add"),
    new("System.Collections.Generic.LinkedList`1", dictionary: false, immutable: false, null, Creation.Mutable, "AddLast"),
    new("System.Collections.Generic.Queue`1", dictionary: false, immutable: false, null, Creation.Capacity, "Enqueue"),
    new("System.Collections.Generic.Stack`1", dictionary: false, immutable: false, null, Creation.Stack, "Push"),
    new("System.Collections.ObjectModel.ObservableCollection`1", dictionary: false, immutable: false, null, Creation.Mutable, "Add"),
    new("System.Collections.ObjectModel.Collection`1", dictionary: false, immutable: false, null, Creation.Mutable, "Add"),
    new("System.Collections.ObjectModel.ReadOnlyCollection`1", dictionary: false, immutable: false, null, Creation.ReadOnlyCollection, "Add"),
    new("System.Collections.Immutable.ImmutableArray`1", dictionary: false, immutable: true, null, Creation.ImmutableArray, "Add"),
    new("System.Collections.Immutable.ImmutableList`1", dictionary: false, immutable: true, null, Creation.Builder, "Add"),
    new("System.Collections.Immutable.ImmutableHashSet`1", dictionary: false, immutable: true, "source.KeyComparer", Creation.Builder, "Add"),
    new("System.Collections.Immutable.ImmutableSortedSet`1", dictionary: false, immutable: true, "source.KeyComparer", Creation.Builder, "Add"),
    new("System.Collections.Immutable.ImmutableQueue`1", dictionary: false, immutable: true, null, Creation.ImmutableQueue, "Enqueue"),
    new("System.Collections.Immutable.ImmutableStack`1", dictionary: false, immutable: true, null, Creation.ImmutableStack, "Push"),
    new("System.Collections.Frozen.FrozenSet`1", dictionary: false, immutable: true, "source.Comparer", Creation.FrozenSet, "Add"),
    new(DictionaryName, dictionary: true, immutable: false, "source.Comparer", Creation.Capacity, "Add"),
    new("System.Collections.Generic.SortedDictionary`2", dictionary: true, immutable: false, "source.Comparer", Creation.Mutable, "Add"),
    new("System.Collections.Generic.SortedList`2", dictionary: true, immutable: false, "source.Comparer", Creation.Capacity, "Add"),
    new("System.Collections.Concurrent.ConcurrentDictionary`2", dictionary: true, immutable: false, "source.Comparer", Creation.ConcurrentDictionary, "TryAdd"),
    new("System.Collections.ObjectModel.ReadOnlyDictionary`2", dictionary: true, immutable: false, null, Creation.ReadOnlyDictionary, null),
    new("System.Collections.Immutable.ImmutableDictionary`2", dictionary: true, immutable: true, "source.KeyComparer, source.ValueComparer", Creation.Builder, "Add"),
    new("System.Collections.Immutable.ImmutableSortedDictionary`2", dictionary: true, immutable: true, "source.KeyComparer, source.ValueComparer", Creation.Builder, "Add"),
    new("System.Collections.Frozen.FrozenDictionary`2", dictionary: true, immutable: true, "source.Comparer", Creation.FrozenDictionary, "Add"),
    new("System.Collections.Generic.IDictionary`2", dictionary: true, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.IReadOnlyDictionary`2", dictionary: true, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.IList`1", dictionary: false, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.ICollection`1", dictionary: false, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.IReadOnlyList`1", dictionary: false, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.IReadOnlyCollection`1", dictionary: false, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.IEnumerable`1", dictionary: false, immutable: false, null, Creation.Interface, "Add"),
    new("System.Collections.Generic.ISet`1", dictionary: false, immutable: false, null, Creation.SetInterface, "Add"),
    new("System.Collections.Generic.IReadOnlySet`1", dictionary: false, immutable: false, null, Creation.SetInterface, "Add")
  ];

  public static readonly ImmutableArray<CollectionKind> EnumerableCases =
    All.Where(caseCollectionKind => !caseCollectionKind.IsInterface && !caseCollectionKind.IsDictionary).ToImmutableArray();
  public static readonly ImmutableArray<CollectionKind> DictionaryCases =
    All.Where(caseCollectionKind => !caseCollectionKind.IsInterface && caseCollectionKind.IsDictionary).ToImmutableArray();

  public string MetadataName { get; } = metadataName;
  public bool IsDictionary { get; } = dictionary;
  public bool IsImmutable { get; } = immutable;
  public string? Comparer { get; } = comparer;
  public Creation CloneCreation { get; } = creation;
  public string? AddMethod { get; } = addMethod;
  public bool IsInterface => CloneCreation is Creation.Interface or Creation.SetInterface;
  public string? ConstructorArguments => CloneCreation switch
  {
    Creation.List or Creation.Stack => "source.Count",
    Creation.Capacity when Comparer is null => "source.Count",
    Creation.Capacity => $"source.Count, {Comparer}",
    _ => Comparer
  };

  public string Factory => MetadataName.Substring(0, MetadataName.IndexOf('`'));
}
