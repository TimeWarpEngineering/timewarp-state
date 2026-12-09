#region Purpose
// Deep-clone test cases (ported from AnyClone) run inside the app by CloneTestPage.
#endregion

#region Design
// They are plain static methods using Shouldly, not MSTest tests, so the page can call them in Server and browser WASM
// and the E2E test can check the result. Each type has a clone-equals case and a mutated-clone-differs case. The page
// runs the 2D and 3D array cases and ModifiedClone_InterfaceObject with the rest. Generated Clone() returns T?, so
// each case asserts ShouldNotBeNull() before comparing or mutating the clone.
#endregion

namespace AnyClone.Tests;

public static class CloneProviderTests
{
  public static void Should_Clone_BasicObject()
  {
    var basicObject = new BasicObject
    {
      BoolValue = true,
      ByteValue = 0x10,
      IntValue = 100,
      LongValue = 10000,
      StringValue = "Test String"
    };
    BasicObject? clonedBasicObject = basicObject.Clone();
    clonedBasicObject.ShouldNotBeNull();

    clonedBasicObject.ShouldBe(basicObject);
  }

  public static void ModifiedClone_Basic_ShouldNotBeEqual()
  {
    var basicObject = new BasicObject
    {
      BoolValue = true,
      ByteValue = 0x10,
      IntValue = 100,
      LongValue = 10000,
      StringValue = "Test String"
    };
    BasicObject? clonedBasicObject = basicObject.Clone();
    clonedBasicObject.ShouldNotBeNull();
    clonedBasicObject.StringValue = "A different string";

    clonedBasicObject.ShouldNotBe(basicObject);
  }

  public static void Should_Clone_ArrayObject()
  {
    var arrayObject = new ArrayObject
    {
      ByteArray = [0x01, 0x02, 0x03, 0x04],
      IntArray = [1, 2, 3, 4],
      DoubleArray = [1.0, 2.0, 3.0, 4.0, 5.0]
    };
    ArrayObject? clonedArrayObject = arrayObject.Clone();
    clonedArrayObject.ShouldNotBeNull();

    clonedArrayObject.ShouldBe(arrayObject);
  }

  public static void Should_Clone_2dMultidimensionalArrayObject()
  {
    var multiDimensional2dArrayObject = new MultiDimensional2dArrayObject
    {
      Int2DArray = new[,] {
                { 1, 2 },
                { 3, 4 },
                { 5, 6 },
                { 7, 8 }
            }
    };
    MultiDimensional2dArrayObject? clonedMultiDimensional2dArrayObject = multiDimensional2dArrayObject.Clone();
    clonedMultiDimensional2dArrayObject.ShouldNotBeNull();

    clonedMultiDimensional2dArrayObject.ShouldBe(multiDimensional2dArrayObject);
  }

  public static void Should_Clone_3dMultidimensionalArrayObject()
  {
    var multiDimensional3dArrayObject = new MultiDimensional3dArrayObject
    {
      Int3DArray = new[,,] {
                { { 1, 2, 3 }, { 4, 5, 6 }, { 7, 8, 9 } },
                { { 10, 11, 12 }, { 13, 14, 15 }, { 16, 17, 18 } }
            }
    };
    MultiDimensional3dArrayObject? clonedMultiDimensional3dArrayObject = multiDimensional3dArrayObject.Clone();
    clonedMultiDimensional3dArrayObject.ShouldNotBeNull();

    clonedMultiDimensional3dArrayObject.ShouldBe(multiDimensional3dArrayObject);
  }

  public static void ModifiedClone_Array_ShouldNotBeEqual()
  {
    var arrayObject = new ArrayObject
    {
      ByteArray = [0x01, 0x02, 0x03, 0x04],
      IntArray = [1, 2, 3, 4],
      DoubleArray = [1.0, 2.0, 3.0, 4.0, 5.0]
    };
    ArrayObject? clonedArrayObject = arrayObject.Clone();
    clonedArrayObject.ShouldNotBeNull();
    clonedArrayObject.ByteArray[2] = 0x10;

    clonedArrayObject.ShouldNotBe(arrayObject);
  }

  public static void Should_Clone_CollectionObject()
  {
    var collectionObject = new CollectionObject
    {
      IntCollection = new List<int> { 1, 2, 3, 4 },
      ObjectCollection = new List<BasicObject>
                {
                    new()
                    {
                        BoolValue = true,
                        ByteValue = 0x10
                    },
                    new()
                    {
                        BoolValue = false,
                        ByteValue = 0x20
                    }
                }
    };
    CollectionObject? clonedCollectionObject = collectionObject.Clone();
    clonedCollectionObject.ShouldNotBeNull();

    clonedCollectionObject.ShouldBe(collectionObject);
  }

  public static void ModifiedClone_Collection_ShouldNotBeEqual()
  {
    var collectionObject = new CollectionObject
    {
      IntCollection = new List<int> { 1, 2, 3, 4 },
      ObjectCollection = new List<BasicObject>
                {
                    new()
                    {
                        BoolValue = true,
                        ByteValue = 0x10
                    },
                    new()
                    {
                        BoolValue = false,
                        ByteValue = 0x20
                    }
                }
    };
    CollectionObject? clonedCollectionObject = collectionObject.Clone();
    clonedCollectionObject.ShouldNotBeNull();
    clonedCollectionObject.ObjectCollection.Skip(1).First().BoolValue = true;

    clonedCollectionObject.ShouldNotBe(collectionObject);
  }

  public static void Should_Clone_DictionaryObject()
  {
    var dictionaryObject = new DictionaryObject
    {
      Collection = {
                    { 1, new BasicObject { IntValue = 1, LongValue = 10 } },
                    { 2, new BasicObject { IntValue = 2, LongValue = 20} },
                    { 3, new BasicObject { IntValue = 3, LongValue = 30} }
                }
    };
    DictionaryObject? clonedDictionaryObject = dictionaryObject.Clone();
    clonedDictionaryObject.ShouldNotBeNull();

    clonedDictionaryObject.ShouldBe(dictionaryObject);
  }

  public static void ModifiedClone_Dictionary_ShouldNotBeEqual()
  {
    var dictionaryObject = new DictionaryObject
    {
      Collection = {
                    { 1, new BasicObject { IntValue = 1, LongValue = 10 } },
                    { 2, new BasicObject { IntValue = 2, LongValue = 20} },
                    { 3, new BasicObject { IntValue = 3, LongValue = 30} }
                }
    };
    DictionaryObject? clonedDictionaryObject = dictionaryObject.Clone();
    clonedDictionaryObject.ShouldNotBeNull();
    clonedDictionaryObject.Collection[2].LongValue = 200;

    clonedDictionaryObject.ShouldNotBe(dictionaryObject);
  }

  public static void Should_Clone_InterfacesObject()
  {
    var interfaceObject = new InterfaceObject
    {
      BoolValue = true,
      IntValue = 10,
      DictionaryValue = new Dictionary<int, BasicObject>
                {
                    { 1, new BasicObject { IntValue = 1, LongValue = 10 } },
                    { 2, new BasicObject { IntValue = 2, LongValue = 20 } },
                    { 3, new BasicObject { IntValue = 3, LongValue = 30 } }
                }
    };
    InterfaceObject? clonedInterfaceObject = interfaceObject.Clone();
    clonedInterfaceObject.ShouldNotBeNull();

    clonedInterfaceObject.ShouldBe(interfaceObject);
  }

  public static void ModifiedClone_InterfaceObject_ShouldNotBeEqual()
  {
    var interfaceObject = new InterfaceObject
    {
      BoolValue = true,
      IntValue = 10,
      DictionaryValue = new Dictionary<int, BasicObject>
                {
                    { 1, new BasicObject { IntValue = 1, LongValue = 10 } },
                    { 2, new BasicObject { IntValue = 2, LongValue = 20 } },
                    { 3, new BasicObject { IntValue = 3, LongValue = 30 } }
                }
    };
    InterfaceObject? clonedInterfaceObject = interfaceObject.Clone();
    clonedInterfaceObject.ShouldNotBeNull();
    clonedInterfaceObject.DictionaryValue[2].StringValue = "Test string";

    clonedInterfaceObject.ShouldNotBe(interfaceObject);
  }

  public static void Should_Clone_ComplexObject()
  {
    using var complexObject = new ComplexObject(100);
    ComplexObject? clonedComplexObject = complexObject.Clone();
    clonedComplexObject.ShouldNotBeNull();

    clonedComplexObject.ShouldBe(complexObject);
  }

  public static void ModifiedClone_ComplexObject_ShouldNotBeEqual()
  {
    using var complexObject = new ComplexObject(100);
    ComplexObject? clonedComplexObject = complexObject.Clone();
    clonedComplexObject.ShouldNotBeNull();
    clonedComplexObject.listOfStrings.Add("new string");

    clonedComplexObject.ShouldNotBe(complexObject);
  }

  public static void Should_Clone_CustomCollectionObject()
  {
    var customCollectionObject = new CustomCollectionObject<BasicObject>(100, "test")
            {
                new() { IntValue = 1, BoolValue = true, ByteValue = 10, LongValue = 100, StringValue = "Test 1" },
                new() { IntValue = 2, BoolValue = false, ByteValue = 20, LongValue = 200, StringValue = "Test 2" },
                new() { IntValue = 3, BoolValue = true, ByteValue = 30, LongValue = 300, StringValue = "Test 3" }
            };
    CustomCollectionObject<BasicObject>? clonedCustomCollectionObject = customCollectionObject.Clone();
    clonedCustomCollectionObject.ShouldNotBeNull();

    clonedCustomCollectionObject.ShouldBe(customCollectionObject);
  }
}
