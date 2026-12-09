#region Purpose
// Checks that the deep cloner copes with a class exposing a LINQ IOrderedEnumerable property.
#endregion

#region Design
// Clones a plain TestState (not a store state) with the Clone() extension and checks the sorted view still yields all
// 7 fruits. Static method, so no host or store is involved.

// Arrange
// Act
// Assert
#endregion

namespace TestState_;

public class Clone_Should
{

  public static void Clone()
  {

    var testState = new TestState();

    TestState? cloneTestState = testState.Clone();
    cloneTestState.ShouldNotBeNull();

    cloneTestState.OrderedEnumerable.Count().ShouldBe(7);
  }
}
