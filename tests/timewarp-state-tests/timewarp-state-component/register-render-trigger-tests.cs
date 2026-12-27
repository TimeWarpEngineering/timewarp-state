#region Purpose
// Tests for RegisterRenderTrigger: a component re-renders only when the selected state property changes.
#endregion

#region Design
// TestStore holds the current and previous state and is put into the component by reflection. Each test sets three
// states: the first re-renders (no previous state), a change to the selected property re-renders, a change to another
// property does not.

// Arrange
// Act and Assert
// Use reflection to set the private Store property
// Make three states to test with
// Previous state will be null
// Act
// Assert
// Because PreviousState is null
// Because the property we are watching has changed
// Because the state has not changed
// IsActive should be the same
// IsActive should have changed
// Test setup code below
// properties below are not used by the tests
// Members below are not used by the tests
#endregion

namespace RegisterRenderTrigger;

public class Should_ 
{
  public static void RegisterRenderTrigger_NullPropertySelector_ThrowsArgumentNullException()
  {
    TestComponent testComponent = new();
    Expression<Func<IState, object?>> expression = null!;

    Should.Throw<ArgumentNullException>(() => testComponent.RegisterRenderTrigger(expression));
  }

  public static void Register_RenderTrigger_With_StringProperty_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { StringProperty = "Initial" };
    TestState state1TestState = new() { StringProperty = "Changed" };
    TestState state2TestState = new() { StringProperty = "Changed", AnotherProperty = "Changed" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.StringProperty;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }

  public static void Register_RenderTrigger_With_NullableString_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { NullableStringProperty = "Initial" };
    TestState state1TestState = new() { NullableStringProperty = "Changed" };
    TestState state2TestState = new() { NullableStringProperty = "Changed", AnotherProperty = "Changed some other property" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.NullableStringProperty;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState); 
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }
  
  public static void Register_RenderTrigger_With_IntProperty_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { IntProperty = 0 };
    TestState state1TestState = new() { IntProperty = 1 };
    TestState state2TestState = new() { IntProperty = 1, AnotherProperty = "Changed" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.IntProperty;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }

  public static void Register_RenderTrigger_With_NullableIntProperty_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { NullableIntProperty = null };
    TestState state1TestState = new() { NullableIntProperty = 1 };
    TestState state2TestState = new() { NullableIntProperty = 1, AnotherProperty = "Changed" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.NullableIntProperty;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }

  public static void Register_RenderTrigger_With_Derived_Bool_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { IntProperty = 0 };
    TestState state1TestState = new() { IntProperty = 0 };
    TestState state2TestState = new() { IntProperty = 1 };
    TestState state3TestState = new() { IntProperty = 1 };
    
    Expression<Func<TestState, object?>> expression = testState => testState.DerivedBoolProperty;

    testComponent.RegisterRenderTrigger(expression);

    testStore.SetState(testState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState); 
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state3TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }
  
  public static void Register_RenderTrigger_With_NullableReferenceProperty_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { NullableReferencePropertyTestThing = null };
    TestState state1TestState = new() { NullableReferencePropertyTestThing = new TestThing() };
    TestState state2TestState = new() { NullableReferencePropertyTestThing = state1TestState.NullableReferencePropertyTestThing, AnotherProperty = "Changed" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.NullableReferencePropertyTestThing;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }

  public static void Register_RenderTrigger_With_ReferenceProperty_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { ReferencePropertyTestThing = new TestThing() };
    TestState state1TestState = new() { ReferencePropertyTestThing = new TestThing() };
    TestState state2TestState = new() { ReferencePropertyTestThing = state1TestState.ReferencePropertyTestThing, AnotherProperty = "Changed" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.ReferencePropertyTestThing;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }

  public static void Register_RenderTrigger_With_NullableReferenceProperty_NestedProperty_PropertySelector()
  {
    TestComponent testComponent = new();
    TestStore testStore = new();
    
    testStore.SetComponentStore(testComponent);
    
    TestState testState = new() { NullableReferencePropertyTestThing = new TestThing { NullableStringProperty = "Initial" } };
    TestState state1TestState = new() { NullableReferencePropertyTestThing = new TestThing { NullableStringProperty = "Changed" } };
    TestState state2TestState = new() { NullableReferencePropertyTestThing = state1TestState.NullableReferencePropertyTestThing, AnotherProperty = "Changed" };
    
    testStore.SetState(testState);
    Expression<Func<TestState, object?>> expression = testState => testState.NullableReferencePropertyTestThing!.NullableStringProperty;

    testComponent.RegisterRenderTrigger(expression);

    testComponent.ShouldNotBeNull();
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state1TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeTrue();
    testStore.SetState(state2TestState);
    testComponent.ShouldReRender(typeof(TestState)).ShouldBeFalse();
  }

  private class TestState:IState
  {
    public string StringProperty { get; set; } = null!;
    public string? NullableStringProperty { get; set; }
    public int IntProperty { get; set; }
    public int? NullableIntProperty { get; set; }
    public string? AnotherProperty { get; set; }
    
    public bool DerivedBoolProperty => IntProperty > 0;
    public TestThing? NullableReferencePropertyTestThing { get; set; }
    public TestThing ReferencePropertyTestThing { get; set; } = null!;


    public ISender<ClientPipeline> Sender { get; set; } = null!;
    public Guid Guid { get; } = Guid.Empty; 
    public void Initialize() => throw new NotImplementedException();
    public void CancelOperations() => throw new NotImplementedException();
  }

  private class TestThing
  {
    public string? NullableStringProperty { get; set; }
    public string? AnotherProperty { get; set; }
    public string StringProperty { get; set; } = null!;
    public int? NullableIntProperty { get; set; }
    public int IntProperty { get; set; }
  }
}

[NotTest]
public class TestComponent : TimeWarpStateComponent
{
  public new void RegisterRenderTrigger<TState>(Expression<Func<TState, object?>> expression) where TState : IState
  {
    base.RegisterRenderTrigger(expression);
  }
}

[NotTest]
public class TestStore : IStore
{
  private IState State { get; set; } = null!;
  private IState PreviousState { get; set; } = null!;
  
  public IState? FindState(Type stateType) => State;

  public IState GetState(Type stateType) => State;
  public TState GetState<TState>() where TState : IState => (TState)State;
  public (IState State, CancellationToken Token) GetForDispatch(Type stateType) => throw new NotSupportedException();

  public void Commit(Type stateType, IState state, CancellationToken cancellationToken) => throw new NotSupportedException();

  public bool TryRollback(Type stateType, IState expectedState, IState originalState) => throw new NotSupportedException();

  public void SetState(IState newState)
  {
    PreviousState = State;
    State = newState;
  }
  public TState? GetPreviousState<TState>() where TState : IState => (TState?)PreviousState;
  
  public void SetComponentStore(TimeWarpStateComponent timeWarpStateComponent)
  {
    PropertyInfo? propertyInfo = typeof(TimeWarpStateComponent).GetProperty("Store", BindingFlags.NonPublic | BindingFlags.Instance);
    propertyInfo?.SetValue(timeWarpStateComponent, this);
  }
  
  public Guid Guid { get; } = Guid.Empty;
  public void Reset() => throw new NotImplementedException();
  public Task WaitForInitializationAsync<TState>() where TState : IState => Task.CompletedTask;
  public Task? FindInitializationTask(Type stateType) => null;
  public void RemoveState<TState>() where TState : IState => throw new NotImplementedException();
}
