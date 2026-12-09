#region Purpose
// Detects parameter changes before base.SetParametersAsync applies incoming values.
#endregion

#region Design
// property.GetValue(this) is the current (old) value: this runs before
// base.SetParametersAsync. parameter.Value is the incoming value from ParameterView.
// Virtual comparators take (current, incoming) in that order so directional
// overrides and trace logs match the documented contract.
// HandleUnregisteredParameter returning true must set RenderReasonDetail here;
// derived classes cannot, because the setter is private.
// Value types and string compare with Equals. Other non-collection reference types compare by reference.
// Collections compare with SequenceEqual on a materialized snapshot, so order is significant.
// IQueryable is never enumerated; a different instance counts as changed.

// Logger is property injected so not available in constructor.
// If no methods are overridden, we can return the base result immediately
// In Should render this won't have set the SetParametersAsyncWasCalled and thus will look like the base behaviour.
// Found an overridden method
// No overridden methods found
// No change if both are null
// Consider it changed if one is null and the other isn't
// Reports whether a collection parameter changed.
// The collection on the component before this parameter set.
// The collection supplied by the parent.
// True when the element snapshots differ, or when either value is an IQueryable
// that is not the same instance.
// Elements are copied before they are compared, so a live collection cannot change mid-comparison.
// An IQueryable is not enumerated.
// Enumerating a query executes it. A different instance is a change.
// Different counts are a change without copying either collection.
// Checks if a complex parameter has changed.
// The current value of the parameter.
// The new value of the parameter.
// True if the parameter has changed, false otherwise.
// This method performs a basic reference comparison by default.
// Value types, enums, and string are compared with Equals and do not reach this method.
// Collections are compared element-wise and do not reach this method.
// Override this method in derived classes to implement custom comparison logic for complex types.
// Note: When overriding, be mindful of the performance implications of your custom comparison logic,
// especially for large or deeply nested objects.
// Default implementation for unregistered parameters
#endregion

namespace TimeWarp.State;

public abstract partial class TimeWarpStateComponent
{
  private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> TypeParameterProperties = new();
  private static readonly ConcurrentDictionary<Type, bool> HasOverriddenMethods = new();
  private bool ParameterTriggered;
  private bool SetParametersAsyncWasCalled;
  public string? SetParametersAsyncWasCalledBy  { get; private set; }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  private Dictionary<string, PropertyInfo> ParameterProperties => 
    TypeParameterProperties.GetOrAdd(GetType(), type => 
      type.GetProperties()
        .Where(p => p.GetCustomAttribute<ParameterAttribute>() != null || 
          p.GetCustomAttribute<CascadingParameterAttribute>() != null)
        .ToDictionary(p => p.Name)
    );

  public override Task SetParametersAsync(ParameterView parameters)
  {
    StateRenderKindObserver.Observe(ServiceProvider, () => RendererInfo.IsInteractive);
    if (Constructed)
    {
      Logger.LogDebug(EventIds.TimeWarpStateComponent_ConstructedEventId, "{ComponentId}: created", Id);
      Constructed = false;
    }
    
    if (!CheckForOverriddenMethods())
    {
      return base.SetParametersAsync(parameters);
    }
    SetParametersAsyncWasCalled = true;
    if (TimeWarpStateOptions is { CaptureRenderCaller: true })
    {
      SetParametersAsyncWasCalledBy = FormatRenderCaller(new StackTrace().GetFrame(1));
    }
    foreach (ParameterValue parameterValue in parameters)
    {
      if (CheckParameterChanged(parameterValue))
      {
        ParameterTriggered = true;
        break;
      }
    }
    return base.SetParametersAsync(parameters);
  }
  
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Looks up four virtual methods on this component type, which the render tree roots. Follow-up: a generated override flag.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Looks up four virtual methods on this component type, which the render tree roots. Follow-up: a generated override flag.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Looks up four virtual methods on this component type, which the render tree roots. Follow-up: a generated override flag.")]
  private bool CheckForOverriddenMethods()
  {
    return HasOverriddenMethods.GetOrAdd(GetType(), type =>
    {
      var baseType = typeof(TimeWarpStateComponent);
      var virtualMethods = new[] 
      { 
        nameof(CheckPrimitiveParameterChanged),
        nameof(CheckCollectionParameterChanged),
        nameof(CheckComplexParameterChanged),
        nameof(HandleUnregisteredParameter)
      };

      foreach (var methodName in virtualMethods)
      {
        var methodInfo = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (methodInfo != null && methodInfo.DeclaringType != baseType)
        {
          return true;
        }
      }
      return false;
    });
  }
  
  private bool CheckParameterChanged(ParameterValue parameterValue)
  {
    if (!ParameterProperties.TryGetValue(parameterValue.Name, out PropertyInfo? propertyInfo))
    {
      Logger.LogDebug
      (
        EventIds.TimeWarpStateComponent_ParameterChangedEventId
        ,"{ComponentId}: Unregistered parameter detected: {ParameterName}"
        ,Id
        ,parameterValue.Name
      );
      
      bool unregisteredParameterChanged = HandleUnregisteredParameter(parameterValue);
      if (unregisteredParameterChanged)
      {
        SetRenderReasonForParameterChange(parameterValue.Name, "Unregistered parameter");
      }

      return unregisteredParameterChanged;
    }

    object? currentValue = propertyInfo.GetValue(this);
    object? incomingValue = parameterValue.Value;
    
    // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
    if (currentValue == null && incomingValue == null)
    {
      return false;
    }

    // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
    if (currentValue == null || incomingValue == null)
    {
      SetRenderReasonForParameterChange(parameterValue.Name, "Null value change");
      return true;
    }
    
    bool changed;
    
    if (ComparesByValue(propertyInfo.PropertyType))
    {
      changed = CheckPrimitiveParameterChanged(currentValue, incomingValue);
    }
    else if (typeof(IEnumerable).IsAssignableFrom(propertyInfo.PropertyType))
    {
      changed = CheckCollectionParameterChanged(currentValue as IEnumerable, incomingValue as IEnumerable);
    }
    else
    {
      changed = CheckComplexParameterChanged(parameterValue.Name, currentValue, incomingValue);
    }
    
    if (changed)
    {
      SetRenderReasonForParameterChange(parameterValue.Name);
      Logger.LogDebug
      (
        EventIds.TimeWarpStateComponent_ParameterChangedEventId
        ,"{ComponentId}: Parameter changed: {ParameterName}"
        ,Id
        ,parameterValue.Name
      );
    }

    return changed;
  }

  private void SetRenderReasonForParameterChange(string parameterName, string detail = "")
  { 
    RenderReasonRenderReasonCategory = RenderReasonCategory.ParameterChanged;
    RenderReasonDetail = string.IsNullOrEmpty(detail) 
      ? $"Parameter '{parameterName}' changed" 
      : $"Parameter '{parameterName}' changed: {detail}";

    Logger.LogDebug
    (
      EventIds.TimeWarpStateComponent_ParameterChangedEventId
      ,"{ComponentId}: Parameter changed: {ParameterDetails}"
      ,Id
      ,new
      {
        Name = parameterName
        ,Detail = detail  
      }
    );
  }
  
  protected virtual bool CheckPrimitiveParameterChanged(object? currentValue, object? newValue)
  {
    return !Equals(currentValue, newValue);
  }

  protected virtual bool CheckCollectionParameterChanged(IEnumerable? currentValue, IEnumerable? newValue)
  {
    if (ReferenceEquals(currentValue, newValue))
    {
      return false;
    }

    if (currentValue is null || newValue is null)
    {
      return true;
    }

    if (currentValue is IQueryable || newValue is IQueryable)
    {
      return true;
    }

    if (currentValue is ICollection currentCollection && newValue is ICollection newCollection
      && currentCollection.Count != newCollection.Count)
    {
      return true;
    }

    object?[] currentItems = Snapshot(currentValue);
    object?[] incomingItems = Snapshot(newValue);
    return !currentItems.SequenceEqual(incomingItems);
  }

  protected virtual bool CheckComplexParameterChanged(string parameterName, object currentValue, object incomingValue)
  {
    Logger.LogDebug
    (
      EventIds.TimeWarpStateComponent_CheckComplexParameterEventId
      ,"{ComponentId}: Checking complex parameter: {ValueTypes}"
      ,Id
      ,new
      {
        ParameterName = parameterName,
        CurrentType = currentValue?.GetType().Name ?? "null",
        IncomingType = incomingValue?.GetType().Name ?? "null"
      }
    );

    bool changed = !ReferenceEquals(currentValue, incomingValue);

    if (changed)
    {
      Logger.LogDebug
      (
        EventIds.TimeWarpStateComponent_ComplexParameterChangedEventId
        ,"{ComponentId}: Complex parameter changed: {Values}"
        ,Id
        ,new
        {
          CurrentValue = currentValue,
          IncomingValue = incomingValue
        }
      );
    }

    return changed;
  }

  protected virtual bool HandleUnregisteredParameter(ParameterValue parameterValue)
  {
    return false;
  }

  private static bool ComparesByValue(Type type)
  {
    Type comparedType = Nullable.GetUnderlyingType(type) ?? type;
    return comparedType.IsValueType || comparedType == typeof(string);
  }

  private static object?[] Snapshot(IEnumerable values)
  {
    return values.Cast<object?>().ToArray();
  }
}
