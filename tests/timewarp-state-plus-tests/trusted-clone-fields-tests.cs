#region Purpose
// Guard the clone planner's exemption for both state base assemblies.
#endregion

#region Design
// Inspect declared instance fields including private and compiler-generated storage. A new field must
// either be ignored or belong to a visible auto-property the generator can copy.
#endregion

namespace TrustedCloneFieldsTests;

public class Should_
{
  public void Account_For_Every_Field_In_Trusted_Bases()
  {
    Type stateType = typeof(State<>);
    Type cacheType = typeof(TimeWarp.State.Plus.State.TimeWarpCacheableState<>);
    stateType.Assembly.GetName().Name.ShouldBe("TimeWarp.State");
    cacheType.Assembly.GetName().Name.ShouldBe("timewarp-state-plus");

    foreach (Type type in new[] { stateType, cacheType })
    {
      foreach (FieldInfo fieldInfo in type.GetFields(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic))
      {
        if (fieldInfo.IsDefined(typeof(System.Runtime.Serialization.IgnoreDataMemberAttribute)))
        {
          continue;
        }

        PropertyInfo propertyInfo = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
          .SingleOrDefault(candidatePropertyInfo => $"<{candidatePropertyInfo.Name}>k__BackingField" == fieldInfo.Name)
          .ShouldNotBeNull($"{type.Name}.{fieldInfo.Name} has no visible property or ignore attribute");
        fieldInfo.IsDefined(typeof(CompilerGeneratedAttribute)).ShouldBeTrue();
        if (type == stateType)
        {
          (propertyInfo.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition == JsonIgnoreCondition.Always ||
            propertyInfo.IsDefined(typeof(System.Runtime.Serialization.IgnoreDataMemberAttribute))).ShouldBeTrue();
        }
      }
    }
  }
}
