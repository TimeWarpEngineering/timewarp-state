#region Purpose
// Clone test object with an int[,] array.
#endregion

#region Design
// Equals flattens both arrays with EnumerableEqual.
#endregion

// ReSharper disable BaseObjectGetHashCodeCallInGetHashCode
// ReSharper disable PropertyCanBeMadeInitOnly.Global
// ReSharper disable MemberCanBePrivate.Global
#pragma warning disable CS8765 // Nullability of type of parameter doesn't match overridden member (possibly because of nullability attributes).
namespace AnyClone.Tests.TestObjects;

[GenerateClone]
public class MultiDimensional2dArrayObject
{
  public int[,] Int2DArray { get; set; } = new int[4, 2];

  public override int GetHashCode() => base.GetHashCode();

  public override bool Equals(object aObject)
  {
    var multiDimensional2dArrayObject = (MultiDimensional2dArrayObject)aObject;
    return Equals(multiDimensional2dArrayObject);
  }

  public bool Equals(MultiDimensional2dArrayObject multiDimensional2dArrayObject) => Int2DArray.EnumerableEqual(multiDimensional2dArrayObject.Int2DArray);
}
