#region Purpose
// Verify the version dialog receives the UTC commit time with either build metadata format.
#endregion

#region Design
// Supply each timestamp through the assembly's metadata. DateTime equality ignores Kind, so check it separately.
#endregion

namespace AssemblyInfo_;

public class CommitDate_Should_
{
  [Input("2026-12-23T23:45:12")]
  [Input("2026-12-23T23:45:12Z")]
  public static void Read_Utc_With_Or_Without_A_Zone(string timestamp)
  {
    Assembly assembly = A.Fake<Assembly>();
    AssemblyMetadataAttribute[] assemblyMetadataAttributes = [new("CommitDate", timestamp)];
    A.CallTo(() => assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), A<bool>._)).Returns(assemblyMetadataAttributes);

    DateTime? commitDate = assembly.GetAssemblyInfo().CommitDate;

    commitDate.ShouldBe(new DateTime(2026, 12, 23, 23, 45, 12, DateTimeKind.Utc));
    commitDate?.Kind.ShouldBe(DateTimeKind.Utc);
  }
}
