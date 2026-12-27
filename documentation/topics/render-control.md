---
uid: TimeWarpState:RenderControl.md
title: Render control
---

# Control when a component renders

`TimeWarpStateComponent` replaces `ShouldRender`. Blazor skips this check on the first render. On that render, `RenderReason` is `None` unless parameter comparison has already recorded `ParameterChanged` or `UntrackedParameter`.

| Category | When the component reports it |
| --- | --- |
| `Event` | Blazor requests a render without a pending reason, as it does after a click |
| `ParameterChanged` | `SetParametersAsync` saw a changed parameter |
| `Subscription` | A subscribed state changed with no trigger registered for it |
| `UntrackedParameter` | The comparison hook admitted an unregistered name and Blazor accepted the assignment |
| `RenderTrigger` | A registered trigger accepted a change to the subscribed state |
| `StateHasChanged` | Component code called the protected `StateHasChanged()` method directly |
| `Forced` | Component code called `ReRender()` without a pending subscription or trigger reason |

`RenderReasonDetail` names the parameter for both `ParameterChanged` and `UntrackedParameter`. An unregistered name uses the detail `Parameter 'Unknown' changed: Unregistered parameter` when `HandleUnregisteredParameter` returns true.

## Subscribe where you read

`GetState<T>()` subscribes the calling component and returns the state. `GetState<T>(placeSubscription: false)` reads without subscribing. Put the subscribing call in the component whose markup reads that state.

With no render trigger, every action on that state calls `ReRender`. Register one property when the markup depends on part of the state:

```csharp
protected override void OnInitialized()
{
  base.OnInitialized();
  RegisterRenderTrigger<ActivityState>(state => state.Count);
}
```

A `Beat` change then returns false from `ShouldReRender`, and this component does not render. A `Count` change still renders, and `ShouldRender` reports `RenderTrigger`. The store still clones the state for the action. The trigger skips the component render, not the clone.

## Parameters

Parameter comparison runs when a derived type overrides `CheckPrimitiveParameterChanged`, `CheckCollectionParameterChanged`, `CheckComplexParameterChanged`, or `HandleUnregisteredParameter`. Without an override, a parameter change that reaches the component is `Event` and is not named.

Override the primitive check and call the base method when the category should be `ParameterChanged` and the detail should name the parameter. Override `CheckComplexParameterChanged` when a new instance can carry the same values. The arguments are the current value, then the incoming value. Return false to skip the render.

`decimal`, `DateTime`, `Guid`, enums, and other value types use `Equals`, the same comparison as primitives. A collection uses `SequenceEqual` on a snapshot of its elements, so a new list of the same length with different items is a change and a new list of the same items is not. An `IQueryable` is not enumerated; a different instance counts as changed.

`HandleUnregisteredParameter` is the hook for a `ParameterView` entry that is not a `[Parameter]` or `[CascadingParameter]`. The base hook returns false. Return true to record `UntrackedParameter` and name the parameter in `RenderReasonDetail`. A property marked `[Parameter(CaptureUnmatchedValues = true)]` lets Blazor capture the extra value and proceed to render. Without one, Blazor rejects the unknown name before that pass renders.

## Render mode

`RendererInfo.Name` and `RendererInfo.IsInteractive` are the host mode. `IsPreRendering` is `!RendererInfo.IsInteractive`. `AssignedRenderMode` is the mode Blazor assigned to the component. On the WebAssembly sample that type name is `InteractiveWebAssemblyRenderMode`.

## Caller names

`TimeWarpStateOptions.CaptureRenderCaller` defaults to false. Set it on a diagnostic host that shows `ShouldRenderWasCalledBy`, `SetParametersAsyncWasCalledBy`, or `StateHasChangedWasCalledBy`. Those strings are `Class.Method`. When the flag is true, each of those three methods allocates a `StackTrace`.

## Sample

[06-Render control](../../samples/06-render-control/readme.md) is a WebAssembly page: label children, a filter compared by reference and one compared by text, a card that renders on every `ActivityState` action, and a card that renders only when `Count` changes.
