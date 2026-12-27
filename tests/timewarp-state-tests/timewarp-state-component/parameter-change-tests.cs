#region Purpose
// Proves parameter comparison: complex argument order, unregistered re-render,
// same-count collection replacement, and equal value types.
#endregion

#region Design
// Test components set the private injected options and logger by reflection and are driven through SetParametersAsync
// with no renderer; the InvalidOperationException thrown after the parameter checks is ignored.
// CheckedParameterComponent overrides the primitive hook and calls the base method, so comparison runs
// while collection and value-type checks stay on the base implementation. OnParametersSet probes ShouldRender
// inside the synchronous pass. After the missing-renderer exception, the veto must already be gone.

// No renderer in this unit test; parameter checks run before base.SetParametersAsync.
#endregion

namespace ParameterChangeTests;

public class Should_
{
  public static void CheckComplexParameterChanged_Receives_Current_Then_Incoming()
  {
    RecordingComplexParameterComponent recordingComplexParameterComponent = new();
    SampleModel sampleModel = new() { Version = 1 };
    SampleModel incomingModelSampleModel = new() { Version = 2 };

    InvokeIgnoringMissingRenderer(() => SetModel(recordingComplexParameterComponent, sampleModel));
    recordingComplexParameterComponent.ModelSampleModel.ShouldBeSameAs(sampleModel);
    recordingComplexParameterComponent.LastCurrentValue.ShouldBeNull();

    InvokeIgnoringMissingRenderer(() => SetModel(recordingComplexParameterComponent, incomingModelSampleModel));

    recordingComplexParameterComponent.LastCurrentValue.ShouldBeSameAs(sampleModel);
    recordingComplexParameterComponent.LastIncomingValue.ShouldBeSameAs(incomingModelSampleModel);
  }

  public static void Admitted_Unknown_Name_Is_Untracked_And_Assignment_Failure_Does_Not_Label_The_Next_Event()
  {
    AllowUnregisteredParameterComponent allowUnregisteredParameterComponent = new();

    InvokeIgnoringMissingRenderer
    (
      () => allowUnregisteredParameterComponent.SetParametersAsync
      (
        ParameterView.FromDictionary
        (
          new Dictionary<string, object?>
          {
            ["Unknown"] = "value"
          }
        )
      )
    );

    allowUnregisteredParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.UntrackedParameter);
    allowUnregisteredParameterComponent.RenderReasonDetail.ShouldBe("Parameter 'Unknown' changed: Unregistered parameter");
    allowUnregisteredParameterComponent.TriggerShouldRender().ShouldBeTrue();
    allowUnregisteredParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.Event);
    allowUnregisteredParameterComponent.RenderReasonDetail.ShouldBeNull();
  }

  public static void Render_With_The_Untracked_Name_When_Blazor_Captures_It()
  {
    CapturingParameterComponent capturingParameterComponent = new();
    Apply(capturingParameterComponent, "Unknown", "value");

    capturingParameterComponent.Attributes!["Unknown"].ShouldBe("value");
    capturingParameterComponent.SynchronousDecision.ShouldBeTrue();
    capturingParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.UntrackedParameter);
    capturingParameterComponent.RenderReasonDetail.ShouldBe("Parameter 'Unknown' changed: Unregistered parameter");
  }

  public static void End_The_Veto_When_Parameter_Assignment_Throws()
  {
    CheckedParameterComponent checkedParameterComponent = new();
    Should.Throw<InvalidOperationException>(() =>
      checkedParameterComponent.SetParametersAsync(ParameterView.FromDictionary(
        new Dictionary<string, object?> { ["Missing"] = 1 })).GetAwaiter().GetResult());
    checkedParameterComponent.AfterFailure().ShouldBeTrue();
    checkedParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.Event);
  }

  public static void SameCount_DifferentItems_Rerenders()
  {
    SampleModel sampleModel = new() { Version = 1 };
    SampleModel secondItemSampleModel = new() { Version = 2 };
    CheckedParameterComponent checkedParameterComponent = ApplyReplacement
    (
      nameof(CheckedParameterComponent.Models),
      new List<SampleModel> { sampleModel, secondItemSampleModel },
      new List<SampleModel>
      {
        new() { Version = 3 },
        new() { Version = 4 }
      }
    );

    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();
    checkedParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.ParameterChanged);
    checkedParameterComponent.RenderReasonDetail.ShouldBe("Parameter 'Models' changed");

    CheckedParameterComponent numbersCheckedParameterComponent = ApplyReplacement
    (
      nameof(CheckedParameterComponent.Numbers),
      new List<int> { 1, 2 },
      new List<int> { 1, 3 }
    );

    numbersCheckedParameterComponent.SynchronousDecision.ShouldBeTrue();
    numbersCheckedParameterComponent.RenderReasonDetail.ShouldBe("Parameter 'Numbers' changed");
  }

  public static void DifferentCount_Rerenders()
  {
    CheckedParameterComponent checkedParameterComponent = ApplyReplacement
    (
      nameof(CheckedParameterComponent.Numbers),
      new List<int> { 1, 2 },
      new List<int> { 1, 2, 3 }
    );

    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();
    checkedParameterComponent.RenderReasonDetail.ShouldBe("Parameter 'Numbers' changed");
  }

  public static void SameItems_DoNotReportAChange()
  {
    SampleModel sampleModel = new() { Version = 1 };
    SampleModel secondItemSampleModel = new() { Version = 2 };
    CheckedParameterComponent checkedParameterComponent = ApplyReplacement
    (
      nameof(CheckedParameterComponent.Models),
      new List<SampleModel> { sampleModel, secondItemSampleModel },
      new List<SampleModel> { sampleModel, secondItemSampleModel }
    );

    checkedParameterComponent.SynchronousDecision.ShouldBeFalse();

    CheckedParameterComponent numbersCheckedParameterComponent = ApplyReplacement
    (
      nameof(CheckedParameterComponent.Numbers),
      new List<int> { 1, 2 },
      new List<int> { 1, 2 }
    );

    numbersCheckedParameterComponent.SynchronousDecision.ShouldBeFalse();
    numbersCheckedParameterComponent.RenderReasonDetail.ShouldBe("Parameter 'Numbers' changed: Null value change");
  }

  public static void Equal_ValueType_Parameters_DoNotReportAChange()
  {
    AssertEqualValueDoesNotReportAChange
    (
      nameof(CheckedParameterComponent.Timestamp),
      new DateTime(2026, 10, 10, 12, 0, 0, DateTimeKind.Utc),
      new DateTime(2026, 10, 11, 12, 0, 0, DateTimeKind.Utc)
    );
    AssertEqualValueDoesNotReportAChange
    (
      nameof(CheckedParameterComponent.Identifier),
      Guid.Parse("11111111-1111-1111-1111-111111111111"),
      Guid.Parse("22222222-2222-2222-2222-222222222222")
    );
    AssertEqualValueDoesNotReportAChange
    (
      nameof(CheckedParameterComponent.Amount),
      12.50m,
      13.00m
    );
    AssertEqualValueDoesNotReportAChange
    (
      nameof(CheckedParameterComponent.NullableAmount),
      12.50m,
      13.00m
    );
    AssertEqualValueDoesNotReportAChange
    (
      nameof(CheckedParameterComponent.KindSampleKind),
      SampleKind.Some,
      SampleKind.Other
    );
    AssertEqualValueDoesNotReportAChange
    (
      nameof(CheckedParameterComponent.PointSamplePoint),
      new SamplePoint { X = 1, Y = 2 },
      new SamplePoint { X = 3, Y = 4 }
    );
  }

  public static void Query_IsNotEnumerated_And_ADifferentInstance_Rerenders()
  {
    CheckedParameterComponent checkedParameterComponent = new();
    ThrowingQuery throwingQuery = new();

    Apply(checkedParameterComponent, nameof(CheckedParameterComponent.Queryable), throwingQuery);
    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();

    ThrowingQuery replacementThrowingQuery = new();
    Apply(checkedParameterComponent, nameof(CheckedParameterComponent.Queryable), replacementThrowingQuery);
    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();
    checkedParameterComponent.RenderReasonDetail.ShouldBe
    (
      $"Parameter '{nameof(CheckedParameterComponent.Queryable)}' changed"
    );

    Apply(checkedParameterComponent, nameof(CheckedParameterComponent.Queryable), replacementThrowingQuery);
    checkedParameterComponent.SynchronousDecision.ShouldBeFalse();
  }

  private static Task SetModel(RecordingComplexParameterComponent recordingComplexParameterComponent, SampleModel sampleModel)
  {
    return recordingComplexParameterComponent.SetParametersAsync
    (
      ParameterView.FromDictionary
      (
        new Dictionary<string, object?>
        {
          [nameof(RecordingComplexParameterComponent.ModelSampleModel)] = sampleModel
        }
      )
    );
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

  private static CheckedParameterComponent ApplyReplacement(string parameterName, object current, object incoming)
  {
    CheckedParameterComponent checkedParameterComponent = new();
    Apply(checkedParameterComponent, parameterName, current);
    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();
    checkedParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.ParameterChanged);

    Apply(checkedParameterComponent, parameterName, incoming);
    return checkedParameterComponent;
  }

  private static void AssertEqualValueDoesNotReportAChange(string parameterName, object value, object different)
  {
    CheckedParameterComponent checkedParameterComponent = new();
    Apply(checkedParameterComponent, parameterName, value);
    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();
    checkedParameterComponent.RenderReason.ShouldBe(TimeWarpStateComponent.RenderReasonCategory.ParameterChanged);
    string? detailAfterChange = checkedParameterComponent.RenderReasonDetail;

    Apply(checkedParameterComponent, parameterName, value);
    checkedParameterComponent.SynchronousDecision.ShouldBeFalse();
    checkedParameterComponent.RenderReasonDetail.ShouldBe(detailAfterChange);

    Apply(checkedParameterComponent, parameterName, different);
    checkedParameterComponent.SynchronousDecision.ShouldBeTrue();
    checkedParameterComponent.RenderReasonDetail.ShouldBe($"Parameter '{parameterName}' changed");
  }

  private static void Apply(CheckedParameterComponent checkedParameterComponent, string parameterName, object? value)
  {
    InvokeIgnoringMissingRenderer
    (
      () => checkedParameterComponent.SetParametersAsync
      (
        ParameterView.FromDictionary
        (
          new Dictionary<string, object?>
          {
            [parameterName] = value
          }
        )
      )
    );
  }

  [NotTest]
  private sealed class ThrowingQuery : IQueryable
  {
    public Type ElementType => typeof(string);

    public Expression Expression => throw new QueryEnumeratedException();

    public IQueryProvider Provider => throw new QueryEnumeratedException();

    public System.Collections.IEnumerator GetEnumerator() => throw new QueryEnumeratedException();
  }

  [NotTest]
  private sealed class QueryEnumeratedException : Exception
  {
  }
}

[NotTest]
public sealed class SampleModel
{
  public int Version { get; init; }
}

[NotTest]
public abstract class TestTimeWarpStateComponent : TimeWarpStateComponent
{
  protected TestTimeWarpStateComponent()
  {
    SetPrivateInjectedProperty("TimeWarpStateOptions", new TimeWarpStateOptions(new ServiceCollection()));
    SetPrivateInjectedProperty("Logger", NullLogger<TimeWarpStateComponent>.Instance);
  }

  private void SetPrivateInjectedProperty(string propertyName, object value)
  {
    PropertyInfo? propertyInfo = typeof(TimeWarpStateComponent).GetProperty(
      propertyName,
      BindingFlags.NonPublic | BindingFlags.Instance);
    propertyInfo.ShouldNotBeNull();
    propertyInfo!.SetValue(this, value);
  }
}

[NotTest]
public class RecordingComplexParameterComponent : TestTimeWarpStateComponent
{
  [Parameter] public SampleModel? ModelSampleModel { get; set; }

  public object? LastCurrentValue { get; private set; }
  public object? LastIncomingValue { get; private set; }

  protected override bool CheckComplexParameterChanged(string parameterName, object currentValue, object incomingValue)
  {
    LastCurrentValue = currentValue;
    LastIncomingValue = incomingValue;
    return !ReferenceEquals(currentValue, incomingValue);
  }
}

[NotTest]
public class AllowUnregisteredParameterComponent : TestTimeWarpStateComponent
{
  public bool TriggerShouldRender() => ShouldRender();

  protected override bool HandleUnregisteredParameter(ParameterValue parameter) => true;
}

[NotTest]
public sealed class CapturingParameterComponent : CheckedParameterComponent
{
  [Parameter(CaptureUnmatchedValues = true)] public Dictionary<string, object>? Attributes { get; set; }

  protected override bool HandleUnregisteredParameter(ParameterValue parameter) => true;
}

[NotTest]
public class CheckedParameterComponent : TestTimeWarpStateComponent
{
  [Parameter] public List<SampleModel>? Models { get; set; }

  [Parameter] public List<int>? Numbers { get; set; }

  [Parameter] public IQueryable? Queryable { get; set; }

  [Parameter] public DateTime Timestamp { get; set; }

  [Parameter] public Guid Identifier { get; set; }

  [Parameter] public decimal Amount { get; set; }

  [Parameter] public decimal? NullableAmount { get; set; }

  [Parameter] public SampleKind KindSampleKind { get; set; }

  [Parameter] public SamplePoint PointSamplePoint { get; set; }

  public bool SynchronousDecision { get; private set; }

  protected override void OnParametersSet()
  {
    base.OnParametersSet();
    SynchronousDecision = ShouldRender();
  }

  public bool AfterFailure() => ShouldRender();

  protected override bool CheckPrimitiveParameterChanged(object? currentValue, object? newValue)
  {
    return base.CheckPrimitiveParameterChanged(currentValue, newValue);
  }
}

public enum SampleKind
{
  None = 0,
  Some = 1,
  Other = 2
}

public struct SamplePoint
{
  public int X { get; init; }

  public int Y { get; init; }
}
