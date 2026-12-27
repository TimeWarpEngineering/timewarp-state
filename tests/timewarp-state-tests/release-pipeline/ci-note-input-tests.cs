#region Purpose
// Proves the `dev ci` note input carries every gate stage as pass, the tools, and the packages, and that the
// Chromium revision and RID read the way the workflow gate compares them (task 150).
#endregion

#region Design
// ReleaseGuard stops at anything outside kanban/. Check the push filter against the build inputs,
// including the package assets the PR classifier opts in.
// CiNoteInput is the same file `dev ci` compiles. The stage list is pinned here and in
// scripts/ci-fast-path-gate.ps1 ($RequiredStages); the test reads that script so the two cannot drift.
// The namespace nests under DevCli.Commands so the linked internal types resolve without a using.
// The JSON is parsed back rather than compared as text, apart from key order, which the note keeps ordinal.
#endregion

namespace DevCli.Commands.CiNoteInputTests;

public class Should_
{
  public static void Record_Every_Gate_Stage_As_Pass()
  {
    string json = CiNoteInput.BuildJson(new Dictionary<string, string>(), []);

    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement stages = jsonDocument.RootElement.GetProperty("stages");
    stages.EnumerateObject().Select(jsonProperty => jsonProperty.Name)
      .ShouldBe(["assert-version-ssot", "build", "e2e", "test", "verify-samples"]);
    stages.EnumerateObject().ShouldAllBe(jsonProperty => jsonProperty.Value.GetString() == "pass");
  }

  public static void Write_Tools_And_Packages_In_Ordinal_Order()
  {
    Dictionary<string, string> tools = new()
    {
      [CiNoteInput.SdkTool] = "11.0.100",
      [CiNoteInput.RidTool] = "linux-x64",
      [CiNoteInput.ChromiumTool] = "1200",
      [CiNoteInput.PlaywrightTool] = "1.64.1"
    };
    CiNotePackage[] packages =
    [
      new("TimeWarp.State.Plus.1.0.0.nupkg", new string('b', 64)),
      new("TimeWarp.State.1.0.0.nupkg", new string('a', 64))
    ];

    using JsonDocument jsonDocument = JsonDocument.Parse(CiNoteInput.BuildJson(tools, packages));

    jsonDocument.RootElement.GetProperty("tools").EnumerateObject().Select(jsonProperty => jsonProperty.Name)
      .ShouldBe(["chromium", "playwright", "rid", "sdk"]);
    jsonDocument.RootElement.GetProperty("tools").GetProperty("sdk").GetString().ShouldBe("11.0.100");
    jsonDocument.RootElement.GetProperty("packages").EnumerateArray()
      .Select(package => $"{package.GetProperty("name").GetString()} {package.GetProperty("sha256").GetString()}")
      .ShouldBe([$"TimeWarp.State.1.0.0.nupkg {new string('a', 64)}", $"TimeWarp.State.Plus.1.0.0.nupkg {new string('b', 64)}"]);
  }

  public static void Read_The_Chromium_Revision_From_Browsers_Json()
  {
    const string BrowsersJson = """
      {"comment":"x","browsers":[{"name":"firefox","revision":"9"},{"name":"chromium","revision":"1187","installByDefault":true}]}
      """;

    CiNoteInput.ReadChromiumRevision(BrowsersJson).ShouldBe("1187");
    CiNoteInput.ReadChromiumRevision("""{"browsers":[]}""").ShouldBeNull();
    CiNoteInput.ReadChromiumRevision("not json").ShouldBeNull();
  }

  public static void Hash_A_File_As_Lowercase_Sha256_Hex()
  {
    string path = Path.GetTempFileName();
    try
    {
      File.WriteAllText(path, "abc");
      CiNoteInput.Sha256Hex(path).ShouldBe("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    }
    finally
    {
      File.Delete(path);
    }
  }

  public static void Name_The_Rid_As_Os_Dash_Arch()
  {
    string rid = CiNoteInput.CurrentRid();

    rid.ShouldMatch("^(linux|osx|win|unknown)-[a-z0-9]+$");
    if (OperatingSystem.IsLinux())
    {
      rid.ShouldStartWith("linux-");
    }
  }

  public static void Match_The_Gate_Script_Stage_List()
  {
    string script = File.ReadAllText(Path.Combine(FindRepoRoot(), "scripts", "ci-fast-path-gate.ps1"));
    const string Prefix = "$RequiredStages = @(";
    string line = script.Split('\n').Single(text => text.StartsWith(Prefix, StringComparison.Ordinal));
    string[] gateStages = [.. line[Prefix.Length..line.IndexOf(')', StringComparison.Ordinal)]
      .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .Select(stage => stage.Trim('\''))];

    gateStages.ShouldBe(CiNoteInput.StageIds);
  }

  public static void Trigger_Master_CI_For_Release_Inputs()
  {
    string root = FindRepoRoot();
    string[] patterns = [.. File.ReadLines(Path.Combine(root, ".github", "workflows", "workflow.yml"))
      .SkipWhile(line => line != "  push:")
      .TakeWhile(line => !line.StartsWith("  release:", StringComparison.Ordinal))
      .SkipWhile(line => line != "    paths:")
      .Skip(1)
      .Where(line => line.StartsWith("      - ", StringComparison.Ordinal))
      .Select(line => line[8..].Trim('\''))];

    using JsonDocument jsonDocument = JsonDocument.Parse(
      File.ReadAllText(Path.Combine(root, ".tools", "timewarp", "dev-cli", "dev.jsonc")),
      new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
    string[] paths = [
      ".editorconfig", "BannedSymbols.txt", ".config/dotnet-tools.json", ".tools/timewarp/dev-cli/dev.jsonc",
      "source/lib/a.cs", "tests/unit/a.cs", "samples/demo/a.cs", "scripts/e2e.cs", "tools/dev-cli/dev.cs",
      "msbuild/build.targets", ".github/workflows/workflow.yml", "timewarp-state.slnx", "Directory.Build.props",
      "Directory.Packages.props", "Directory.Build.targets", "global.json", "nuget.config", "kanban/task.md",
      .. jsonDocument.RootElement.GetProperty("pullRequestBuild").GetProperty("buildPaths").EnumerateArray()
        .Select(element => element.GetString()!)
    ];
    foreach (string path in paths)
    {
      bool triggers = patterns.Any(pattern => pattern.EndsWith("/**", StringComparison.Ordinal)
        ? path.StartsWith(pattern[..^2], StringComparison.Ordinal)
        : !path.Contains('/') && pattern.StartsWith('*')
          ? path.EndsWith(pattern[1..], StringComparison.Ordinal)
          : path == pattern);
      triggers.ShouldBe(ReleaseGuard.FindShippingPath([path]) is not null, path);
    }
  }

  private static string FindRepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-state.slnx")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo?.FullName ?? throw new InvalidOperationException("timewarp-state.slnx not found above the test output.");
  }
}
