#region Purpose
// Cancellation and reference-assembly record clone regressions.
#endregion

#region Design
// The cancelled plan throws before it emits. The record clone runs against the implementation image.
#endregion

namespace StateCloneSourceGenerator_;

public class Should_Stop_When_Planning_Is_Cancelled
{
  public static void Given_Already_Cancelled_Token()
  {
    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create("Cancelled");
    StateClonePlanner stateClonePlanner = new(compilationCSharpCompilation);
    Should.Throw<OperationCanceledException>(() => stateClonePlanner.Plan([], new CancellationToken(true)));
  }
}

public class Should_Clone_Reference_Assembly_Record
{
  public static void Given_Unsealed_Record_Without_EqualityContract_Field()
  {
    const string BaseSource =
      """
      namespace Foreign;

      public record Dto(string Name, int Count);
      """;

    const string DerivedSource =
      """
      using TimeWarp.State;

      [GenerateClone]
      public sealed class Holder
      {
        public Foreign.Dto? Dto { get; set; }
      }
      """;

    (GeneratorDriverRunResult generatorDriverRunResult, Compilation outputCompilation, Assembly loadedAssembly) =
      StateCloneGeneratorTestDriver.LoadReferenceClone(BaseSource, DerivedSource, "ForeignRecord");
    generatorDriverRunResult.Diagnostics.ShouldBeEmpty();
    string source = StateCloneGeneratorTestDriver.CloneSource(generatorDriverRunResult).ShouldNotBeNull();
    source.ShouldNotContain("EqualityContract");
    source.ShouldContain("<Name>k__BackingField");
    source.ShouldContain("<Count>k__BackingField");
    CorrectnessDiagnostics.GeneratedErrors(outputCompilation).ShouldBeEmpty();

    Type holderType = loadedAssembly.GetType("Holder").ShouldNotBeNull();
    object holder = Activator.CreateInstance(holderType).ShouldNotBeNull();
    PropertyInfo propertyInfo = holderType.GetProperty("Dto").ShouldNotBeNull();
    object dto = Activator.CreateInstance(propertyInfo.PropertyType, "ada", 3).ShouldNotBeNull();
    propertyInfo.SetValue(holder, dto);

    MethodInfo methodInfo = loadedAssembly.GetType("TimeWarp.Features.Cloning.GeneratedCloneExtensions")
      .ShouldNotBeNull()
      .GetMethods()
      .Single(methodInfo => methodInfo.Name == "Clone");
    object cloned = Invoke(methodInfo, holder).ShouldNotBeNull();
    object clonedDto = propertyInfo.GetValue(cloned).ShouldNotBeNull();
    clonedDto.ShouldNotBeSameAs(dto);
    propertyInfo.PropertyType.GetProperty("Name")!.GetValue(clonedDto).ShouldBe("ada");
    propertyInfo.PropertyType.GetProperty("Count")!.GetValue(clonedDto).ShouldBe(3);
  }

  private static object? Invoke(MethodInfo methodInfo, object target)
  {
    try
    {
      return methodInfo.Invoke(null, [target]);
    }
    catch (TargetInvocationException targetInvocationException) when (targetInvocationException.InnerException is not null)
    {
      throw targetInvocationException.InnerException;
    }
  }
}
