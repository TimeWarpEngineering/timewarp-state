#region Purpose
// Runs the generated clone for ICloneable members and subtypes, overloaded and dependency constructors, required members,
// records, private constructors, [CloneShared] injected services, and [field: CloneShared] on an auto-property.
#endregion

#region Design
// Fixtures are in generated-clone-shape-fixtures.cs and generated-clone-extra-fixtures.cs. ServiceState and TestNavigationManager are
// shared with the pipeline tests (shared/service-state-fixtures.cs), as is RecordingLogger (shared/recording-logger.cs); ServiceState is a State<T>, so the generator still emits
// its clone and the module initializer registers it.

// CloneableBase.Clone() returns a CloneableBase even for the subclass; that is the user's Clone(), not a cast error.
#endregion

namespace GeneratedCloneShapeTests;

public partial class Should_
{
  public void Cast_Inherited_ICloneable_Result_To_The_Declared_Type()
  {
    var cloneableHolder = new CloneableHolder
    {
      CloneableCloneableBase = new CloneableDerived { V = 1, W = 2 },
      BasePlainBase = new CloneableDerived { V = 3, W = 4 },
      HiddenPlainBase = CloneableHolder.MakeHidden(5)
    };

    CloneableHolder cloneCloneableHolder = cloneableHolder.Clone()!;

    cloneCloneableHolder.CloneableCloneableBase.ShouldBeOfType<CloneableBase>().V.ShouldBe(101);
    cloneCloneableHolder.BasePlainBase.ShouldBeOfType<CloneableBase>().V.ShouldBe(103);
    cloneCloneableHolder.HiddenPlainBase.ShouldNotBeNull().V.ShouldBe(5);
    cloneCloneableHolder.HiddenPlainBase.ShouldNotBeSameAs(cloneableHolder.HiddenPlainBase);
  }

  public void Construct_With_Typed_Default_Arguments()
  {
    var constructorShapes = new ConstructorShapes { Money = new Money(5m), RequiredRequiredHolder = new RequiredHolder { Name = "n", Count = 2 } };

    ConstructorShapes cloneConstructorShapes = constructorShapes.Clone()!;

    cloneConstructorShapes.Money!.Amount.ShouldBe(5m);
    cloneConstructorShapes.RequiredRequiredHolder!.Name.ShouldBe("n");
    cloneConstructorShapes.RequiredRequiredHolder.Count.ShouldBe(2);
  }

  public void Clone_State_Whose_Constructor_Takes_A_Service()
  {
    var clockState = new ClockState(new Clock()) { Ticks = 7 };

    var cloneClockState = (ClockState)StateCloneRegistry.Clone(clockState);

    cloneClockState.Ticks.ShouldBe(7);
    cloneClockState.HasClock.ShouldBeFalse();
  }

  public void Share_Injected_Services_By_Reference()
  {
    RecordingLogger<ServiceState> recordingLogger = new();
    using HttpClient httpClient = new();
    NavigationManager navigationManager = new TestNavigationManager();
    var serviceState = new ServiceState(recordingLogger, httpClient, navigationManager) { Count = 4 };

    var cloneServiceState = (ServiceState)StateCloneRegistry.Clone(serviceState);

    cloneServiceState.ShouldNotBeSameAs(serviceState);
    cloneServiceState.Count.ShouldBe(4);
    cloneServiceState.Logger.ShouldBeSameAs(recordingLogger);
    cloneServiceState.HttpClient.ShouldBeSameAs(httpClient);
    cloneServiceState.NavigationManager.ShouldBeSameAs(navigationManager);
    cloneServiceState.Guid.ShouldNotBe(serviceState.Guid);
    cloneServiceState.NavigationManager.BaseUri.ShouldBe("https://example.test/");

    cloneServiceState.Logger.LogInformation("clone kept the logger");

    LogEntry logEntry = recordingLogger.Entries.ShouldHaveSingleItem();
    logEntry.LevelLogLevel.ShouldBe(LogLevel.Information);
    logEntry.Message.ShouldBe("clone kept the logger");
  }

  public void Clone_Record_Class_And_Record_Struct_Members()
  {
    Item item = new() { V = 1 };
    Item pointTagItem = new() { V = 2 };
    RecordHolder recordHolder = new()
    {
      PersonPersonRecord = new PersonRecord("ada", item) { Age = 36 },
      Point = new Point(7, pointTagItem)
    };

    RecordHolder cloneRecordHolder = recordHolder.Clone()!;

    cloneRecordHolder.PersonPersonRecord.ShouldNotBeNull();
    cloneRecordHolder.PersonPersonRecord.ShouldNotBeSameAs(recordHolder.PersonPersonRecord);
    cloneRecordHolder.PersonPersonRecord.Name.ShouldBe("ada");
    cloneRecordHolder.PersonPersonRecord.Age.ShouldBe(36);
    cloneRecordHolder.PersonPersonRecord.item.V.ShouldBe(1);
    cloneRecordHolder.PersonPersonRecord.item.ShouldNotBeSameAs(item);
    cloneRecordHolder.Point.X.ShouldBe(7);
    cloneRecordHolder.Point.item.V.ShouldBe(2);
    cloneRecordHolder.Point.item.ShouldNotBeSameAs(pointTagItem);
    recordHolder.PersonPersonRecord.item.ShouldBeSameAs(item);
  }

  public void Clone_Member_With_Private_Constructor()
  {
    HiddenHolder hiddenHolder = new() { Hidden = Hidden.Create(5) };

    HiddenHolder cloneHiddenHolder = hiddenHolder.Clone()!;

    cloneHiddenHolder.Hidden.ShouldNotBeNull();
    cloneHiddenHolder.Hidden.ShouldNotBeSameAs(hiddenHolder.Hidden);
    cloneHiddenHolder.Hidden.N.ShouldBe(5);
    cloneHiddenHolder.Hidden.N = 6;
    hiddenHolder.Hidden.N.ShouldBe(5);
  }

  public void Share_Auto_Property_Marked_With_Field_Target_CloneShared()
  {
    Clock clock = new();
    FieldSharedHolder fieldSharedHolder = new() { SharedClock = clock, OwnItem = new Item { V = 4 } };

    FieldSharedHolder cloneFieldSharedHolder = fieldSharedHolder.Clone()!;

    cloneFieldSharedHolder.SharedClock.ShouldBeSameAs(clock);
    cloneFieldSharedHolder.OwnItem!.V.ShouldBe(4);
    cloneFieldSharedHolder.OwnItem.ShouldNotBeSameAs(fieldSharedHolder.OwnItem);
  }
}
