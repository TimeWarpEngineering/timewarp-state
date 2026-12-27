#region Purpose
// Verify UTC commit times and abbreviated commit hashes for the version dialog.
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

public class ShortHash_Should_
{
  [Input("1.0.0+0123456789abcdef", "0123456")]
  [Input("1.0.0+abcd", "abcd")]
  public static void Return_Up_To_Seven_Leading_Characters(string version, string expected) =>
    ReadShortHash(version).ShouldBe(expected);

  public static void Return_Null_Without_A_Commit() =>
    ReadShortHash("1.0.0").ShouldBeNull();

  private static string? ReadShortHash(string version)
  {
    Assembly assembly = A.Fake<Assembly>();
    A.CallTo(() => assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), A<bool>._)).Returns(Array.Empty<AssemblyMetadataAttribute>());
    AssemblyInformationalVersionAttribute[] versions = [new(version)];
    A.CallTo(() => assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), A<bool>._)).Returns(versions);

    return assembly.GetAssemblyInfo().ShortHash;
  }
}
