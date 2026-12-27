#region Purpose
// Exercise constructor selection, deferred collection registration and dictionary wrapping in generated clones.
#endregion

#region Design
// Both copy constructors dereference their argument. Each collection is reached before its element,
// so the element's back edge completes a second traversal of the collection.
#endregion

namespace GeneratedCloneShapeTests;

public partial class Should_
{
  [GenerateClone, NotTest]
  public sealed class PublicCopy
  {
    public int Value;
    public PublicCopy(PublicCopy otherPublicCopy) => Value = otherPublicCopy.Value;
    public PublicCopy(int value, int offset) => Value = value + offset;
  }

  [GenerateClone, NotTest]
  public sealed class PrivateCopy
  {
    public int Value;
    private PrivateCopy(PrivateCopy otherPrivateCopy) => Value = otherPrivateCopy.Value;
    private PrivateCopy(int value, int offset) => Value = value + offset;
    public static PrivateCopy Create() => new(3, 4);
  }

  public void Skip_Public_And_Private_Copy_Constructors()
  {
    new PublicCopy(1, 2).Clone()!.Value.ShouldBe(3);
    PrivateCopy.Create().Clone()!.Value.ShouldBe(7);
  }

  [GenerateClone, NotTest]
  public sealed class CollectionRoot
  {
    public ImmutableList<CollectionEdge>? Items;
    public FrozenDictionary<string, CollectionEdge>? FrozenDictionary;
    public System.Collections.ObjectModel.ReadOnlyDictionary<string, Item>? ReadOnlyDictionary;
    public SortedDictionary<string, Item>? SortedDictionary;
  }

  [NotTest]
  public sealed class CollectionEdge
  {
    public ImmutableList<CollectionEdge>? Parent;
    public FrozenDictionary<string, CollectionEdge>? ParentFrozenDictionary;
  }

  public void Keep_One_Clone_Per_Cyclic_Collection()
  {
    var listCollectionEdge = new CollectionEdge();
    var indexCollectionEdge = new CollectionEdge();
    listCollectionEdge.Parent = ImmutableList.Create(listCollectionEdge);
    indexCollectionEdge.ParentFrozenDictionary = new Dictionary<string, CollectionEdge> { ["key"] = indexCollectionEdge }.ToFrozenDictionary();
    var collectionRoot = new CollectionRoot { Items = listCollectionEdge.Parent, FrozenDictionary = indexCollectionEdge.ParentFrozenDictionary };

    CollectionRoot cloneCollectionRoot = collectionRoot.Clone()!;

    cloneCollectionRoot.Items![0].ShouldNotBeSameAs(listCollectionEdge);
    cloneCollectionRoot.Items[0].Parent.ShouldBeSameAs(cloneCollectionRoot.Items);
    cloneCollectionRoot.FrozenDictionary!["key"].ShouldNotBeSameAs(indexCollectionEdge);
    cloneCollectionRoot.FrozenDictionary["key"].ParentFrozenDictionary.ShouldBeSameAs(cloneCollectionRoot.FrozenDictionary);
  }

  public void Wrap_The_Same_Cloned_Dictionary_With_Its_Comparer()
  {
    SortedDictionary<string, Item> sortedDictionary = new(StringComparer.OrdinalIgnoreCase) { ["A"] = new Item() };
    var collectionRoot = new CollectionRoot { ReadOnlyDictionary = new(sortedDictionary), SortedDictionary = sortedDictionary };

    CollectionRoot cloneCollectionRoot = collectionRoot.Clone()!;

    cloneCollectionRoot.ReadOnlyDictionary!["a"].ShouldNotBeSameAs(sortedDictionary["A"]);
    cloneCollectionRoot.SortedDictionary!.Comparer.ShouldBeSameAs(sortedDictionary.Comparer);
    cloneCollectionRoot.SortedDictionary["B"] = new Item();
    cloneCollectionRoot.ReadOnlyDictionary["b"].ShouldBeSameAs(cloneCollectionRoot.SortedDictionary["B"]);
    sortedDictionary.Count.ShouldBe(1);
  }
}
