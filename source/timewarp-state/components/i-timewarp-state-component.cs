#region Purpose
// The minimum contract a component needs for TimeWarp.State subscriptions to re-render it (Id, ReRender, ShouldReRender).
#endregion

#region Design
// An interface so any Blazor component can participate without inheriting TimeWarpStateComponent. ShouldReRender
// defaults to true through a default interface method.

// Minimum implementation needed for TimeWarp.State to function
// <![CDATA[
// public class YourBaseComponent : BlazorComponent, ITimeWarpStateComponent
// static readonly ConcurrentDictionary s_InstanceCounts = new();
// public TimeWarpStateComponent()
// string name = GetType().Name;
// int count = s_InstanceCounts.AddOrUpdate(name, 1, (key, value) => value + 1);
// Id = $"{name}-{count}";
// public string Id { get; }
// public void ReRender() => StateHasChanged();
// Determines whether the component should re-render for the given state.
// The type of the state being checked.
// true if the component should re-render based on the state and its previous values; otherwise, false.
#endregion

namespace TimeWarp.State;


public interface ITimeWarpStateComponent
{
  string Id { get; }
  
  void ReRender();

  bool ShouldReRender(Type stateType) => true;
}
