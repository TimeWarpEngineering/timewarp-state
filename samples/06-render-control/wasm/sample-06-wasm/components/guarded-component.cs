#region Purpose
// Opts a component into parameter diffing so an unchanged parent render can be skipped.
#endregion

#region Design
// Parameter comparison runs only when a derived type overrides CheckPrimitiveParameterChanged,
// CheckCollectionParameterChanged, CheckComplexParameterChanged, or HandleUnregisteredParameter.
// Without an override, SetParametersAsync skips comparison. ShouldRender reports Event
// when Blazor requests a render after assigning the parameters.
// This type overrides the primitive check and keeps the base equality test.

// Skips a render when primitive parameters are unchanged.
#endregion

namespace Sample06Wasm.Components;

public class GuardedComponent : TracingComponent
{
  protected override bool CheckPrimitiveParameterChanged(object? currentValue, object? newValue)
  {
    return base.CheckPrimitiveParameterChanged(currentValue, newValue);
  }
}
