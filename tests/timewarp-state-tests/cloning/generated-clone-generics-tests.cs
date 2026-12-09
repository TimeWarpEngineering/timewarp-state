#region Purpose
// Runs the generated clone for generic declaring types, types nested in generic types, generic state bases, tuples,
// KeyValuePair, Nullable structs, and null or default members that the clone must carry through unchanged.
#endregion

#region Design
// Fixtures are in generated-clone-shape-fixtures.cs and generated-clone-extra-fixtures.cs. These tests execute the emitted
// code, not a reflection path. Compile-only coverage of the same shapes is in the source generator tests.
#endregion

namespace GeneratedCloneShapeTests;

public partial class Should_
{
  public void Clone_Fields_Declared_On_Generic_Types()
  {
    var usesWrapper = new UsesWrapper { WWrapper = new Wrapper<Item> { Value = new Item { V = 3 } } };

    UsesWrapper cloneUsesWrapper = usesWrapper.Clone()!;

    cloneUsesWrapper.WWrapper.Value!.V.ShouldBe(3);
    cloneUsesWrapper.WWrapper.Value.ShouldNotBeSameAs(usesWrapper.WWrapper.Value);
  }

  public void Clone_Fields_Declared_On_Types_Nested_In_Generic_Types()
  {
    var usesNested = new UsesNested { Inner = new Outer<Item>.Inner { Value = new Item { V = 6 } } };
    usesNested.Inner.Values.Add(new Item { V = 7 });

    UsesNested cloneUsesNested = usesNested.Clone()!;

    cloneUsesNested.Inner!.Value!.V.ShouldBe(6);
    cloneUsesNested.Inner.Value.ShouldNotBeSameAs(usesNested.Inner.Value);
    cloneUsesNested.Inner.Values[0].V.ShouldBe(7);
    cloneUsesNested.Inner.Values.ShouldNotBeSameAs(usesNested.Inner.Values);
  }

  public void Clone_State_With_Generic_Base_Fields()
  {
    var histState = new HistState { Count = 2 };
    histState.History.Add(new HistState { Count = 1 });
    histState.Previous = histState;

    var cloneHistState = (HistState)StateCloneRegistry.Clone(histState);

    cloneHistState.Count.ShouldBe(2);
    cloneHistState.History.Count.ShouldBe(1);
    cloneHistState.History[0].ShouldNotBeSameAs(histState.History[0]);
    cloneHistState.Previous.ShouldBeSameAs(cloneHistState);
    cloneHistState.Guid.ShouldNotBe(histState.Guid);
  }

  public void Clone_Tuples_KeyValuePairs_And_Nullable_Structs()
  {
    var valueShapes = new ValueShapes
    {
      Tuple = ("a", new Item { V = 1 }),
      Pairs = [new KeyValuePair<string, Item>("k", new Item { V = 2 })],
      Box = new Box { Values = [1, 2] }
    };

    ValueShapes cloneValueShapes = valueShapes.Clone()!;

    cloneValueShapes.Tuple.Name.ShouldBe("a");
    cloneValueShapes.Tuple.It.ShouldNotBeSameAs(valueShapes.Tuple.It);
    cloneValueShapes.Pairs[0].Value.ShouldNotBeSameAs(valueShapes.Pairs[0].Value);
    cloneValueShapes.Pairs[0].Value.V.ShouldBe(2);
    cloneValueShapes.Box!.Value.Values.ShouldNotBeSameAs(valueShapes.Box!.Value.Values);
    cloneValueShapes.Box.Value.Values.ShouldBe([1, 2]);
  }


  public void Preserve_Null_Reference_And_Nullable_Box_Members()
  {
    NullShapes nullShapes = new();
    nullShapes.SingleItem.ShouldBeNull();
    nullShapes.NullBox.ShouldBeNull();
    nullShapes.NullList.ShouldBeNull();

    NullShapes cloneNullShapes = nullShapes.Clone()!;

    cloneNullShapes.ShouldNotBeSameAs(nullShapes);
    cloneNullShapes.SingleItem.ShouldBeNull();
    cloneNullShapes.NullBox.ShouldBeNull();
    cloneNullShapes.NullList.ShouldBeNull();
  }

  public void Preserve_Empty_And_Default_ImmutableArray_Members()
  {
    NullShapes nullShapes = new();
    nullShapes.EmptyArray.IsEmpty.ShouldBeTrue();
    nullShapes.DefaultArray.IsDefault.ShouldBeTrue();

    NullShapes cloneNullShapes = nullShapes.Clone()!;

    cloneNullShapes.EmptyArray.IsDefault.ShouldBeFalse();
    cloneNullShapes.EmptyArray.IsEmpty.ShouldBeTrue();
    cloneNullShapes.DefaultArray.IsDefault.ShouldBeTrue();
  }

  public void Preserve_Default_Tuple_Members()
  {
    NullShapes nullShapes = new();

    NullShapes cloneNullShapes = nullShapes.Clone()!;

    cloneNullShapes.DefaultTuple.Name.ShouldBeNull();
    cloneNullShapes.DefaultTuple.It.ShouldBeNull();
    cloneNullShapes.DefaultValueTuple.ShouldBe(default);
  }

  public void Clone_Members_That_Are_Set_Beside_Null_Members()
  {
    NullShapes nullShapes = new() { SingleItem = new Item { V = 9 }, NullBox = new Box { Values = [4] } };

    NullShapes cloneNullShapes = nullShapes.Clone()!;

    cloneNullShapes.SingleItem!.V.ShouldBe(9);
    cloneNullShapes.SingleItem.ShouldNotBeSameAs(nullShapes.SingleItem);
    cloneNullShapes.NullBox!.Value.Values.ShouldBe([4]);
    cloneNullShapes.NullBox.Value.Values.ShouldNotBeSameAs(nullShapes.NullBox.Value.Values);
    cloneNullShapes.NullList.ShouldBeNull();
  }
}
