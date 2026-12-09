#region Purpose
// Checks that cloning CounterState copies Count and gives the clone a new Guid.
#endregion

#region Design
// Seeds Count with the test-only Initialize(count) and calls the Clone() extension directly.

// Arrange
// Act
// Assert
#endregion

namespace CounterState_;

public class Clone_Should : BaseTest
{
  public Clone_Should(ClientHost clientHost) : base(clientHost)
  {
    CounterState = Store.GetState<CounterState>();
  }

  private CounterState CounterState { get; set; }

  public void Clone()
  {
    CounterState.Initialize(count: 15);

    CounterState? counterState = CounterState.Clone();
    counterState.ShouldNotBeNull();

    CounterState.ShouldNotBeSameAs(counterState);
    CounterState.Count.ShouldBe(counterState.Count);
    CounterState.Guid.ShouldNotBe(counterState.Guid);
  }
}
