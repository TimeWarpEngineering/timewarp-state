#region Purpose
// Tests for CaptureRenderCaller: off by default, and when on, ShouldRender, StateHasChanged and SetParametersAsync
// record the calling class and method.
#endregion

#region Design
// TestRenderCallerComponent sets the private injected options and logger by reflection, and its trigger methods are
// NoInlining so the captured caller is stable. There is no renderer, so the InvalidOperationException thrown after
// capture is ignored.

// No renderer in this unit test; capture runs before InvokeAsync.
// No renderer in this unit test; capture runs before base.SetParametersAsync.
#endregion

namespace CaptureRenderCaller;

public class Should_
{
  public static void Options_Default_CaptureRenderCaller_Is_False()
  {
    TimeWarpStateOptions timeWarpStateOptions = new(new ServiceCollection());
    timeWarpStateOptions.CaptureRenderCaller.ShouldBeFalse();
  }

  public static void Flag_Off_Leaves_Caller_Properties_Null()
  {
    TestRenderCallerComponent testRenderCallerComponent = new(captureRenderCaller: false);

    testRenderCallerComponent.TriggerShouldRender();
    InvokeIgnoringMissingRenderer(testRenderCallerComponent.TriggerStateHasChanged);
    InvokeIgnoringMissingRenderer(testRenderCallerComponent.TriggerSetParametersAsync);

    testRenderCallerComponent.ShouldRenderWasCalledBy.ShouldBeNull();
    testRenderCallerComponent.StateHasChangedWasCalledBy.ShouldBeNull();
    testRenderCallerComponent.SetParametersAsyncWasCalledBy.ShouldBeNull();
  }

  public static void Flag_On_Captures_Class_Method_From_ShouldRender()
  {
    TestRenderCallerComponent testRenderCallerComponent = new(captureRenderCaller: true);

    testRenderCallerComponent.TriggerShouldRender();

    testRenderCallerComponent.ShouldRenderWasCalledBy.ShouldBe(
      $"{nameof(TestRenderCallerComponent)}.{nameof(TestRenderCallerComponent.TriggerShouldRender)}");
  }

  public static void Flag_On_Captures_Class_Method_From_StateHasChanged()
  {
    TestRenderCallerComponent testRenderCallerComponent = new(captureRenderCaller: true);

    InvokeIgnoringMissingRenderer(testRenderCallerComponent.TriggerStateHasChanged);

    testRenderCallerComponent.StateHasChangedWasCalledBy.ShouldBe(
      $"{nameof(TestRenderCallerComponent)}.{nameof(TestRenderCallerComponent.TriggerStateHasChanged)}");
  }

  public static void Flag_On_Captures_Class_Method_From_SetParametersAsync()
  {
    TestRenderCallerComponent testRenderCallerComponent = new(captureRenderCaller: true);

    InvokeIgnoringMissingRenderer(testRenderCallerComponent.TriggerSetParametersAsync);

    testRenderCallerComponent.SetParametersAsyncWasCalledBy.ShouldBe(
      $"{nameof(TestRenderCallerComponent)}.{nameof(TestRenderCallerComponent.TriggerSetParametersAsync)}");
  }

  private static void InvokeIgnoringMissingRenderer(Action action)
  {
    try
    {
      action();
    }
    catch (InvalidOperationException)
    {
    }
  }

  private static void InvokeIgnoringMissingRenderer(Func<Task> action)
  {
    try
    {
      action().GetAwaiter().GetResult();
    }
    catch (InvalidOperationException)
    {
    }
  }
}

[NotTest]
public class TestRenderCallerComponent : TimeWarpStateComponent
{
  public TestRenderCallerComponent(bool captureRenderCaller)
  {
    TimeWarpStateOptions timeWarpStateOptions = new(new ServiceCollection())
    {
      CaptureRenderCaller = captureRenderCaller
    };
    SetPrivateInjectedProperty("TimeWarpStateOptions", timeWarpStateOptions);
    SetPrivateInjectedProperty("Logger", NullLogger<TimeWarpStateComponent>.Instance);
  }

  [MethodImpl(MethodImplOptions.NoInlining)]
  public bool TriggerShouldRender() => ShouldRender();

  [MethodImpl(MethodImplOptions.NoInlining)]
  public void TriggerStateHasChanged() => StateHasChanged();

  [MethodImpl(MethodImplOptions.NoInlining)]
  public Task TriggerSetParametersAsync() => SetParametersAsync(ParameterView.Empty);

  protected override bool HandleUnregisteredParameter(ParameterValue parameter) => false;

  private void SetPrivateInjectedProperty(string propertyName, object value)
  {
    PropertyInfo? propertyInfo = typeof(TimeWarpStateComponent).GetProperty(
      propertyName,
      BindingFlags.NonPublic | BindingFlags.Instance);
    propertyInfo.ShouldNotBeNull();
    propertyInfo!.SetValue(this, value);
  }
}
