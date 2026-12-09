#region Purpose
// Clone test object with a delegate, an event, a get-only property, a private field and IDisposable; also ATestClass.
#endregion

#region Design
// The constructor builds the nested ATestClass instances, so a clone must copy get-only and private members. Equals
// compares the fields, the list and the nested objects, not the delegate or event.

// this doesn't do anything
#endregion

// ReSharper disable ClassWithVirtualMembersNeverInherited.Global
// ReSharper disable InconsistentNaming
// ReSharper disable FieldCanBeMadeReadOnly.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable FieldCanBeMadeReadOnly.Local
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable MemberCanBeMadeStatic.Local
// ReSharper disable BaseObjectGetHashCodeCallInGetHashCode
// ReSharper disable PropertyCanBeMadeInitOnly.Global
// ReSharper disable ArrangeMethodOrOperatorBody
// ReSharper disable EventNeverSubscribedTo.Global
// ReSharper disable UnusedParameter.Global
#pragma warning disable CS0067 // Event is never used
#pragma warning disable CS8767 // Nullability of reference types in type of parameter doesn't match implicitly implemented member (possibly because of nullability attributes).
#pragma warning disable CS8765 // Nullability of type of parameter doesn't match overridden member (possibly because of nullability attributes).
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
namespace AnyClone.Tests.TestObjects;

[GenerateClone]
public class ComplexObject : IEquatable<ComplexObject>, IDisposable
{
  private bool _isDisposed;
  private readonly int _constField;

  public delegate void TestDelegate(int value);
  public TestDelegate MyTestDelegate { get; set; }
  public event TestDelegate OnTestDelegate;
  public List<string> listOfStrings = [];
  public ATestClass TestClassNoSetterATestClass { get; }
#pragma warning disable IDE0044 // Add readonly modifier
  private ATestClass _anotherTestClassATestClass;
#pragma warning restore IDE0044 // Add readonly modifier

  public ComplexObject(int initialValue)
  {
    _isDisposed = false;
    _constField = initialValue;
    MyTestDelegate = MyTestMethod;

    TestClassNoSetterATestClass = new ATestClass
    {
      Name = "Read-only Property test",
      Description = "A class assigned to a public read-only property",
      TestInterface = new InterfaceObject { BoolValue = false, IntValue = 456 }
    };

    _anotherTestClassATestClass = new ATestClass
    {
      Name = "Private field test",
      Description = "A class assigned to a private field",
      TestInterface = new InterfaceObject { BoolValue = true, IntValue = 123 }
    };
  }

  private void MyTestMethod(int value)
  {
  }

  public override int GetHashCode() => base.GetHashCode();
  public override bool Equals(object aObject)
  {
    var complexObject = (ComplexObject)aObject;
    return Equals(complexObject);
  }

  public bool Equals(ComplexObject complexObject)
  {
    bool e1 = _isDisposed == complexObject._isDisposed;
    bool e2 = _constField == complexObject._constField;
    bool e3 = listOfStrings.AsEnumerable().SequenceEqual(complexObject.listOfStrings);
    bool e4 = TestClassNoSetterATestClass.Equals(complexObject.TestClassNoSetterATestClass);
    bool e5 = _anotherTestClassATestClass.Equals(complexObject._anotherTestClassATestClass);

    return e1 && e2 && e3 && e4 && e5;
  }

  protected virtual void Dispose(bool isDisposing) => _isDisposed = true;

  public void Dispose()
  {
    Dispose(true);
    GC.SuppressFinalize(this);
  }
}

public class ATestClass : IEquatable<ATestClass>
{
  public string Name { get; set; }
  public string Description { get; set; }
  public ITestInterface TestInterface { get; set; }

  public override int GetHashCode() => base.GetHashCode();
  public override bool Equals(object aObject)
  {
    var basicObjectATestClass = (ATestClass)aObject;
    return Equals(basicObjectATestClass);
  }

  public bool Equals(ATestClass aTestClass)
  {
    return Name.Equals(aTestClass.Name, StringComparison.CurrentCulture)
        && Description.Equals(aTestClass.Description, StringComparison.CurrentCulture)
        && TestInterface.Equals(aTestClass.TestInterface);
  }
}
