#region Purpose
// Detects parameter changes before base.SetParametersAsync applies incoming values.
#endregion

#region Design
// DeclaredOnly includes private cascading properties as we walk each intermediate base class.
// property.GetValue(this) is the current (old) value: this runs before
// base.SetParametersAsync. parameter.Value is the incoming value from ParameterView.
// Virtual comparators take (current, incoming) in that order so directional
// overrides and trace logs match the documented contract.
// HandleUnregisteredParameter returning true must set RenderReasonDetail here;
// derived classes cannot, because the setter is private.
// Value types and string compare with Equals. Other non-collection reference types compare by reference.
// Collections compare with SequenceEqual on a materialized snapshot, so order is significant.
// IQueryable is never enumerated; a different instance counts as changed.
// Logger is property injected, so it is not available in the constructor.
// When a derived class overrides none of the comparison methods, SetParametersAsync returns the base result at
// once. The synchronous veto never spans an await, even when the initial render skips ShouldRender.
// Two null values are no change. One null value and one non-null value are a change.
// CheckCollectionParameterChanged compares the collection on the component before this parameter set with the
// collection supplied by the parent. It copies the elements before it compares them, so a live collection
// cannot change mid-comparison. Different counts are a change without copying either collection. An
// IQueryable is not enumerated, because enumerating a query executes it; a different instance is a change.
// CheckComplexParameterChanged compares the current value with the new value by reference. Value types, enums,
// string, and collections are compared elsewhere and do not reach it. A derived class overrides it for custom
// comparison of complex types, and should keep that comparison cheap for large or deeply nested objects.
// HandleUnregisteredParameter is the default for parameters with no registered comparer.
#endregion

namespace TimeWarp.State;

public abstract partial class TimeWarpStateComponent
{
  private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> TypeParameterProperties = new();
  private static readonly ConcurrentDictionary<Type, bool> HasOverriddenMethods = new();
  public string? SetParametersAsyncWasCalledBy  { get; private set; }

  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The component type is rooted by the render tree. Blazor keeps [Parameter] properties. Follow-up: a generated parameter map.")]
  private Dictionary<string, PropertyInfo> ParameterProperties =>
    TypeParameterProperties.GetOrAdd(GetType(), type =>
    {
      Dictionary<string, PropertyInfo> properties = new(StringComparer.OrdinalIgnoreCase);
      for (Type? currentType = type; currentType != null; currentType = currentType.BaseType)
      {
        foreach (PropertyInfo propertyInfo in currentType.GetProperties
          (BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
          if (propertyInfo.GetCustomAttribute<ParameterAttribute>() != null ||
              propertyInfo.GetCustomAttribute<CascadingParameterAttribute>() != null)
          {
            properties.TryAdd(propertyInfo.Name, propertyInfo);
          }
        }
      }
      return properties;
    });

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
    if (TimeWarpStateOptions is { CaptureRenderCaller: true })
    {
      SetParametersAsyncWasCalledBy = FormatRenderCaller(new StackTrace().GetFrame(1));
    }
    RenderReasonCategory previousRenderReasonCategory = PendingRenderReasonCategory;
    bool previousVeto = VetoParameterRender;
    try
    {
      bool changed = false;
      foreach (ParameterValue parameterValue in parameters)
      {
        if (CheckParameterChanged(parameterValue))
        {
          changed = true;
          break;
        }
      }

      VetoParameterRender = !changed;
      return base.SetParametersAsync(parameters);
    }
    finally
    {
      VetoParameterRender = previousVeto;
      PendingRenderReasonCategory = previousRenderReasonCategory;
    }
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
        SetRenderReasonForParameterChange(parameterValue.Name, "Unregistered parameter", RenderReasonCategory.UntrackedParameter);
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

  private void SetRenderReasonForParameterChange
  (
    string parameterName,
    string detail = "",
    RenderReasonCategory renderReasonCategory = RenderReasonCategory.ParameterChanged
  )
  {
    PendingRenderReasonCategory = renderReasonCategory;
    RenderReason = renderReasonCategory;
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
