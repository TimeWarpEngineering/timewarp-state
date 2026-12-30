#region Purpose
// Check sample discovery and mandatory inputs.
#endregion

#region Design
// Each fixture omits just the input under test and leaves unrelated projects discoverable.
#endregion

namespace TimeWarp.State.Packaging;

public class SampleInputs_Should_
{
  private const string Host = "00-state-action-handler/auto/sample-00-auto/sample-00-auto/sample-00-auto.csproj";
  private const string Client = "00-state-action-handler/auto/sample-00-auto/sample-00-auto-client/sample-00-auto-client.csproj";
  private const string Trimmed = "05-persistence/wasm/sample-05-wasm/sample-05-wasm.csproj";

  public static void RejectMissingDirectory() => CheckMissing(null);
  public static void RejectMissingPackagedHost() => CheckMissing(Host);
  public static void RejectMissingPackagedClient() => CheckMissing(Client);
  public static void RejectMissingTrimmedProject() => CheckMissing(Trimmed);

  public static void ExcludeOnlyTheExperimentAndBuildOutputs()
  {
    DevCli.SampleInputs.ShouldVerify(Path.Combine("netwasm", "probe.csproj")).ShouldBeFalse();
    DevCli.SampleInputs.ShouldVerify("netwasm/nested/project.csproj").ShouldBeFalse();
    DevCli.SampleInputs.ShouldVerify("07-console/bin/generated.csproj").ShouldBeFalse();
    DevCli.SampleInputs.ShouldVerify("07-console/obj/generated.csproj").ShouldBeFalse();
    DevCli.SampleInputs.ShouldVerify("netwasm-other/project.csproj").ShouldBeTrue();
    DevCli.SampleInputs.ShouldVerify(Host).ShouldBeTrue();
    DevCli.SampleInputs.ShouldVerify(Trimmed).ShouldBeTrue();
  }

  private static void CheckMissing(string? omitted)
  {
    DirectoryInfo rootDirectoryInfo = Directory.CreateTempSubdirectory();
    try
    {
      string samples = Path.Combine(rootDirectoryInfo.FullName, "samples");
      if (omitted is null)
      {
        DevCli.SampleInputs.Missing(samples).ShouldBe(samples);
        return;
      }

      foreach (string project in new[] { Host, Client, Trimmed, "renamed.csproj" })
      {
        string path = Path.Combine(samples, project);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "<Project />");
      }

      DevCli.SampleInputs.Missing(samples).ShouldBeNull();
      string missing = Path.Combine(samples, omitted);
      File.Delete(missing);
      DevCli.SampleInputs.Missing(samples).ShouldBe(missing);
    }
    finally
    {
      rootDirectoryInfo.Delete(recursive: true);
    }
  }
}
