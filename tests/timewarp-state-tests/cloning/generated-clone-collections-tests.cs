#region Purpose
// Runs the generated clone for collection and hierarchy shapes: BCL values behind collection interfaces, polymorphic members,
// generic subtypes, ImmutableStack order, sorted and linked collections, StringBuilder, immutable and frozen sets and queues,
// ConcurrentDictionary, and collection subclasses.
#endregion

#region Design
// Fixtures are in generated-clone-shape-fixtures.cs and generated-clone-extra-fixtures.cs. Where a collection is mutable the test
// mutates the clone and checks the original is untouched. Where it is immutable it checks element identity: the generator deep
// copies reference-type elements and shares value-type collections.

// Immutable: changing the clone's collection builds a new one and leaves the original's alone.
// The subclass's own property is copied too.
#endregion

namespace GeneratedCloneShapeTests;

public partial class Should_
{
  public void Clone_Bcl_Values_Behind_Collection_Interfaces()
  {
    var interfaceShapes = new InterfaceShapes
    {
      ImmutableItems = ImmutableList.Create(new Item { V = 1 }),
      ImmutableLookup = ImmutableDictionary<string, int>.Empty.Add("a", 1),
      Lazy = Enumerable.Range(1, 2).Select(index => new Item { V = index }),
      ReadOnly = new List<Item> { new() { V = 4 } }.AsReadOnly(),
      Set = new SortedSet<int> { 3, 1 },
      Array = new[] { new Item { V = 5 } }
    };

    InterfaceShapes cloneInterfaceShapes = interfaceShapes.Clone()!;

    cloneInterfaceShapes.ImmutableItems.Count.ShouldBe(1);
    cloneInterfaceShapes.ImmutableItems.ShouldBeOfType<ImmutableList<Item>>();
    cloneInterfaceShapes.ImmutableItems.First().ShouldNotBeSameAs(interfaceShapes.ImmutableItems.First());
    cloneInterfaceShapes.ImmutableLookup.ShouldBeSameAs(interfaceShapes.ImmutableLookup);
    cloneInterfaceShapes.Lazy.Select(item => item.V).ShouldBe([1, 2]);
    cloneInterfaceShapes.Lazy.ShouldBeOfType<List<Item>>();
    cloneInterfaceShapes.ReadOnly.ShouldBeOfType<System.Collections.ObjectModel.ReadOnlyCollection<Item>>();
    cloneInterfaceShapes.ReadOnly[0].ShouldNotBeSameAs(interfaceShapes.ReadOnly[0]);
    cloneInterfaceShapes.Set.ShouldBeOfType<SortedSet<int>>();
    cloneInterfaceShapes.Set.ShouldBe([1, 3]);
    cloneInterfaceShapes.Array.ShouldBeOfType<Item[]>();
    cloneInterfaceShapes.Array.First().ShouldNotBeSameAs(interfaceShapes.Array.First());
  }

  public void Keep_Runtime_Type_Of_Polymorphic_Members()
  {
    var drawing = new Drawing
    {
      SingleShape = new Circle { X = 1, Radius = 5 },
      All = [new Shape { X = 1 }, new Circle { X = 2, Radius = 3 }, new Ring { Radius = 4, Inner = 2 }]
    };

    Drawing cloneDrawing = drawing.Clone()!;

    Circle circle = cloneDrawing.SingleShape.ShouldBeOfType<Circle>();
    circle.Radius.ShouldBe(5);
    circle.ShouldNotBeSameAs(drawing.SingleShape);
    cloneDrawing.All[0].ShouldBeOfType<Shape>();
    cloneDrawing.All[1].ShouldBeOfType<Circle>().Radius.ShouldBe(3);
    cloneDrawing.All[2].ShouldBeOfType<Ring>().Inner.ShouldBe(2);
  }

  public void Keep_Runtime_Type_Of_Generic_Subtypes_Of_Generic_Members()
  {
    var list = new List<Item> { new() { V = 1 } };
    var genericHierarchies = new GenericHierarchies
    {
      ClassGenericBase = new GenericDerived<int> { V = 1, W = 2 },
      AbstractAbstractBase = new AbstractDerived<int> { V = 3 },
      Result = new Ok<List<Item>>(list),
      FailureResult = new Err<int>("bad"),
      InterfaceResult = new GenericResult<int> { V = 5 }
    };

    GenericHierarchies cloneGenericHierarchies = genericHierarchies.Clone()!;

    GenericDerived<int> genericDerived = cloneGenericHierarchies.ClassGenericBase.ShouldBeOfType<GenericDerived<int>>();
    genericDerived.V.ShouldBe(1);
    genericDerived.W.ShouldBe(2);
    genericDerived.ShouldNotBeSameAs(genericHierarchies.ClassGenericBase);
    cloneGenericHierarchies.AbstractAbstractBase.ShouldBeOfType<AbstractDerived<int>>().V.ShouldBe(3);
    Ok<List<Item>> ok = cloneGenericHierarchies.Result.ShouldBeOfType<Ok<List<Item>>>();
    ok.Value.ShouldNotBeSameAs(list);
    ok.Value[0].V.ShouldBe(1);
    ok.Value[0].ShouldNotBeSameAs(list[0]);
    cloneGenericHierarchies.FailureResult.ShouldBeOfType<Err<int>>().Message.ShouldBe("bad");
    cloneGenericHierarchies.InterfaceResult.ShouldBeOfType<GenericResult<int>>().V.ShouldBe(5);
    cloneGenericHierarchies.InterfaceResult.ShouldNotBeSameAs(genericHierarchies.InterfaceResult);
  }

  public void Keep_ImmutableStack_Order()
  {
    var stackHolder = new StackHolder
    {
      StackImmutableStack = ImmutableStack<Item>.Empty.Push(new Item { V = 1 }).Push(new Item { V = 2 })
    };

    StackHolder cloneStackHolder = stackHolder.Clone()!;

    cloneStackHolder.StackImmutableStack.Select(item => item.V).ShouldBe([2, 1]);
    cloneStackHolder.StackImmutableStack.Peek().ShouldNotBeSameAs(stackHolder.StackImmutableStack.Peek());
  }

  public void Clone_Sorted_Linked_And_StringBuilder_Members()
  {
    var bclShapes = new BclShapes();
    bclShapes.SortedSortedDictionary["b"] = 2;
    bclShapes.SortedSortedDictionary["a"] = 1;
    bclShapes.LinkedLinkedList.AddLast(new Item { V = 1 });
    bclShapes.LinkedLinkedList.AddLast(new Item { V = 2 });
    bclShapes.BuilderStringBuilder.Append("hello");

    BclShapes cloneBclShapes = bclShapes.Clone()!;

    cloneBclShapes.SortedSortedDictionary.Keys.ShouldBe(["a", "b"]);
    cloneBclShapes.LinkedLinkedList.Select(item => item.V).ShouldBe([1, 2]);
    cloneBclShapes.LinkedLinkedList.First!.Value.ShouldNotBeSameAs(bclShapes.LinkedLinkedList.First!.Value);
    cloneBclShapes.BuilderStringBuilder.ToString().ShouldBe("hello");
    cloneBclShapes.BuilderStringBuilder.ShouldNotBeSameAs(bclShapes.BuilderStringBuilder);
  }


  public void Clone_Immutable_Queue_And_HashSet_Elements()
  {
    Item firstItem = new() { V = 1 };
    Item secondItem = new() { V = 2 };
    ImmutableAndFrozenShapes immutableAndFrozenShapes = new()
    {
      QueueImmutableQueue = ImmutableQueue<Item>.Empty.Enqueue(firstItem).Enqueue(secondItem),
      Set = ImmutableHashSet<Item>.Empty.Add(firstItem),
      Numbers = ImmutableHashSet<int>.Empty.Add(3).Add(4)
    };

    ImmutableAndFrozenShapes cloneImmutableAndFrozenShapes = immutableAndFrozenShapes.Clone()!;

    cloneImmutableAndFrozenShapes.QueueImmutableQueue.Select(item => item.V).ShouldBe([1, 2]);
    cloneImmutableAndFrozenShapes.QueueImmutableQueue.Peek().ShouldNotBeSameAs(firstItem);
    cloneImmutableAndFrozenShapes.QueueImmutableQueue.ShouldNotContain(firstItem);
    cloneImmutableAndFrozenShapes.Set.Count.ShouldBe(1);
    cloneImmutableAndFrozenShapes.Set.Single().V.ShouldBe(1);
    cloneImmutableAndFrozenShapes.Set.Single().ShouldNotBeSameAs(firstItem);
    cloneImmutableAndFrozenShapes.Numbers.OrderBy(number => number).ShouldBe([3, 4]);

    ImmutableQueue<Item> immutableQueue = cloneImmutableAndFrozenShapes.QueueImmutableQueue.Enqueue(new Item { V = 3 });
    immutableQueue.Count().ShouldBe(3);
    immutableAndFrozenShapes.QueueImmutableQueue.Count().ShouldBe(2);
  }

  public void Clone_Frozen_Set_And_Dictionary_Elements()
  {
    Item item = new() { V = 1 };
    ImmutableAndFrozenShapes immutableAndFrozenShapes = new()
    {
      FrozenFrozenSet = new[] { item }.ToFrozenSet(),
      FrozenNumbersFrozenSet = new[] { 5, 6 }.ToFrozenSet(),
      FrozenMapFrozenDictionary = new Dictionary<string, Item> { ["k"] = item }.ToFrozenDictionary()
    };

    ImmutableAndFrozenShapes cloneImmutableAndFrozenShapes = immutableAndFrozenShapes.Clone()!;

    cloneImmutableAndFrozenShapes.FrozenFrozenSet.Count.ShouldBe(1);
    cloneImmutableAndFrozenShapes.FrozenFrozenSet.Single().V.ShouldBe(1);
    cloneImmutableAndFrozenShapes.FrozenFrozenSet.Single().ShouldNotBeSameAs(item);
    cloneImmutableAndFrozenShapes.FrozenNumbersFrozenSet.OrderBy(number => number).ShouldBe([5, 6]);
    cloneImmutableAndFrozenShapes.FrozenMapFrozenDictionary.Count.ShouldBe(1);
    cloneImmutableAndFrozenShapes.FrozenMapFrozenDictionary["k"].V.ShouldBe(1);
    cloneImmutableAndFrozenShapes.FrozenMapFrozenDictionary["k"].ShouldNotBeSameAs(item);
    item.V.ShouldBe(1);
  }

  public void Clone_Empty_Immutable_And_Frozen_Collections()
  {
    ImmutableAndFrozenShapes immutableAndFrozenShapes = new();

    ImmutableAndFrozenShapes cloneImmutableAndFrozenShapes = immutableAndFrozenShapes.Clone()!;

    cloneImmutableAndFrozenShapes.QueueImmutableQueue.IsEmpty.ShouldBeTrue();
    cloneImmutableAndFrozenShapes.Set.IsEmpty.ShouldBeTrue();
    cloneImmutableAndFrozenShapes.FrozenFrozenSet.Count.ShouldBe(0);
    cloneImmutableAndFrozenShapes.FrozenMapFrozenDictionary.Count.ShouldBe(0);
  }

  public void Clone_ConcurrentDictionary_Without_Sharing_Entries()
  {
    ConcurrentShapes concurrentShapes = new();
    concurrentShapes.Map["a"] = new Item { V = 1 };
    concurrentShapes.Map["b"] = new Item { V = 2 };

    ConcurrentShapes cloneConcurrentShapes = concurrentShapes.Clone()!;

    cloneConcurrentShapes.Map.ShouldNotBeSameAs(concurrentShapes.Map);
    cloneConcurrentShapes.Map.Count.ShouldBe(2);
    cloneConcurrentShapes.Map["a"].V.ShouldBe(1);
    cloneConcurrentShapes.Map["a"].ShouldNotBeSameAs(concurrentShapes.Map["a"]);
    cloneConcurrentShapes.Map.TryAdd("c", new Item { V = 3 }).ShouldBeTrue();
    cloneConcurrentShapes.Map["b"].V = 20;
    concurrentShapes.Map.ContainsKey("c").ShouldBeFalse();
    concurrentShapes.Map["b"].V.ShouldBe(2);
  }

  public void Clone_Collection_Subclass_Elements_Without_Sharing()
  {
    SubclassHolder subclassHolder = new();
    subclassHolder.TaggedTaggedList.Tag = "tag";
    subclassHolder.TaggedTaggedList.Add(new Item { V = 1 });

    SubclassHolder cloneSubclassHolder = subclassHolder.Clone()!;

    cloneSubclassHolder.TaggedTaggedList.ShouldNotBeSameAs(subclassHolder.TaggedTaggedList);
    cloneSubclassHolder.TaggedTaggedList.Count.ShouldBe(1);
    cloneSubclassHolder.TaggedTaggedList[0].V.ShouldBe(1);
    cloneSubclassHolder.TaggedTaggedList[0].ShouldNotBeSameAs(subclassHolder.TaggedTaggedList[0]);
    cloneSubclassHolder.TaggedTaggedList.Add(new Item { V = 2 });
    subclassHolder.TaggedTaggedList.Count.ShouldBe(1);
    cloneSubclassHolder.TaggedTaggedList.Tag.ShouldBe("tag");
  }
}
