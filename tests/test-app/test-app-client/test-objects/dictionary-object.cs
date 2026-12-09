#region Purpose
// Clone test object holding an IDictionary<int, BasicObject>.
#endregion

#region Design
// Equals uses DictionaryComparer to compare keys and values, so changing a value in the clone makes it unequal.
#endregion

// ReSharper disable BaseObjectGetHashCodeCallInGetHashCode
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
#pragma warning disable CS8767 // Nullability of reference types in type of parameter doesn't match implicitly implemented member (possibly because of nullability attributes).
#pragma warning disable CS8765 // Nullability of type of parameter doesn't match overridden member (possibly because of nullability attributes).
namespace AnyClone.Tests.TestObjects;

[GenerateClone]
public class DictionaryObject : IEquatable<DictionaryObject>
{
  public IDictionary<int, BasicObject> Collection { get; set; } = new Dictionary<int, BasicObject>();

  public override int GetHashCode() => base.GetHashCode();
  public override bool Equals(object aObject)
  {
    var dictionaryObject = (DictionaryObject)aObject;
    return Equals(dictionaryObject);
  }

  public bool Equals(DictionaryObject other)
  {
    var dictionaryComparer = new DictionaryComparer<int, BasicObject>();
    return dictionaryComparer.Equals(Collection, other.Collection);
  }
}
