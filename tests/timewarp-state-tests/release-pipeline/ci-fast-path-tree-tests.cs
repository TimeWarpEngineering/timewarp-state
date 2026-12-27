#region Purpose
// Pins the CI fast-path kanban-only rule (task 162): two trees that differ only under kanban/ strip to the same
// tree, and a one-byte change under source/ does not. Pins the ancestor walk (task 163): a note two kanban-only
// commits behind the candidate hits, a commit that differs outside kanban/ stops the chain, and the walk stops
// after ten ancestors.
#endregion

#region Design
// For retention tests the temporary repository doubles as origin, so the real remote stays untouched.
// Runs the real rule: pwsh dot-sources scripts/ci-fast-path-tree.ps1 (the file the workflow gate dot-sources)
// inside a throwaway git repository built in the temp folder. Trees come from `git write-tree`; the walk tests
// build commits with `git commit-tree --no-gpg-sign` and fixed author and committer variables, and put notes on
// trees the way `dev ci` does. GIT_CONFIG_GLOBAL and GIT_CONFIG_NOSYSTEM keep the user's git config (signing,
// hooks) out. GIT_DIR and GIT_WORK_TREE point at the temp repository so a git hook environment around the test
// run cannot redirect git. Processes go through Amuru (ProcessStartInfo is banned).

// why: task 162 review round 1 M1, rename detection listed only kanban/a.cs and the reason named no path
// why: task 163, PR #694 run 44330457502 missed the attested commit one land-pr commit behind the PR head
// older's tree equals HEAD's outside kanban/ and has a note: reaching it would have been a hit.
#endregion

namespace DevCli.Commands.CiFastPathTreeTests;

public class Should_
{
  public static async Task Strip_Trees_That_Differ_Only_Under_Kanban_To_The_Same_Tree()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string before = await tempRepository.WriteTreeAsync();
    await tempRepository.WriteFileAsync("kanban/to-do/001-task/task.md", "# Task\n\nmoved and edited\n");
    await tempRepository.WriteFileAsync("kanban/done/002-new/task.md", "# New\n");
    string after = await tempRepository.WriteTreeAsync();

    after.ShouldNotBe(before);
    (await tempRepository.StripAsync(after)).ShouldBe(await tempRepository.StripAsync(before));
    (await tempRepository.DifferenceAsync(before, after)).ShouldBeEmpty();
  }

  public static async Task Keep_Trees_Apart_When_One_Byte_Under_Source_Differs()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string before = await tempRepository.WriteTreeAsync();
    await tempRepository.WriteFileAsync("source/lib/a.cs", "class A { }\n ");
    string after = await tempRepository.WriteTreeAsync();

    (await tempRepository.StripAsync(after)).ShouldNotBe(await tempRepository.StripAsync(before));
    (await tempRepository.DifferenceAsync(before, after)).ShouldBe("differs outside kanban/: source/lib/a.cs");
  }

  public static async Task Name_The_Source_Path_When_A_File_Moves_Into_Kanban()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string before = await tempRepository.WriteTreeAsync();
    await tempRepository.MoveFileAsync("source/lib/a.cs", "kanban/a.cs");
    string after = await tempRepository.WriteTreeAsync();

    (await tempRepository.DifferenceAsync(before, after)).ShouldBe("differs outside kanban/: source/lib/a.cs");
  }

  public static async Task Keep_Trees_Apart_When_A_Nested_Kanban_Folder_Differs()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string before = await tempRepository.WriteTreeAsync();
    await tempRepository.WriteFileAsync("source/kanban/note.md", "not the board\n");
    string after = await tempRepository.WriteTreeAsync();

    (await tempRepository.StripAsync(after)).ShouldNotBe(await tempRepository.StripAsync(before));
  }

  public static async Task Hit_The_Attested_Commit_Two_Kanban_Only_Commits_Behind_The_Candidate()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string attested = await tempRepository.CommitAsync(null);
    await tempRepository.NoteAsync(attested);
    await tempRepository.WriteFileAsync("kanban/to-do/001-task/task.md", "# Task\n\nlanded\n");
    string landed = await tempRepository.CommitAsync(attested);
    await tempRepository.WriteFileAsync("kanban/done/001-task/task.md", "# Task\n");
    string head = await tempRepository.CommitAsync(landed);
    await tempRepository.WriteFileAsync("kanban/done/002-merge/task.md", "# Master\n");
    string mergeTree = await tempRepository.WriteTreeAsync();

    string result = await tempRepository.FindAsync(mergeTree, ("pr-head", head));

    result.ShouldBe($"hit pr-head ancestor 2 {attested} {await tempRepository.TreeOfAsync(attested)}");
  }

  public static async Task Stop_The_Chain_At_A_Commit_That_Differs_Outside_Kanban()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    await tempRepository.WriteFileAsync("source/lib/a.cs", "class A { int b; }\n");
    await tempRepository.WriteFileAsync("kanban/to-do/001-task/task.md", "# Task\n\nolder\n");
    string older = await tempRepository.CommitAsync(null);
    await tempRepository.NoteAsync(older);
    await tempRepository.WriteFileAsync("source/lib/a.cs", "class A { }\n");
    await tempRepository.WriteFileAsync("kanban/to-do/001-task/task.md", "# Task\n");
    string attested = await tempRepository.CommitAsync(older);
    await tempRepository.NoteAsync(attested);
    await tempRepository.WriteFileAsync("source/lib/a.cs", "class A { int b; }\n");
    string source = await tempRepository.CommitAsync(attested);
    await tempRepository.WriteFileAsync("kanban/done/001-task/task.md", "# Task\n");
    string head = await tempRepository.CommitAsync(source);

    string result = await tempRepository.FindAsync(await tempRepository.TreeOfAsync(head), ("pr-head", head));

    result.ShouldStartWith("miss ");
    result.ShouldContain(
      $"pr-head ancestor 2 {attested}: attested tree {await tempRepository.TreeOfAsync(attested)} differs outside kanban/: source/lib/a.cs");
    result.ShouldNotContain(older);
  }

  public static async Task Stop_The_Chain_After_Ten_Ancestors()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string attested = await tempRepository.CommitAsync(null);
    await tempRepository.NoteAsync(attested);
    string commit = attested;
    string tenth = attested;
    for (int index = 1; index <= 11; index++)
    {
      await tempRepository.WriteFileAsync($"kanban/done/{index:000}-task/task.md", "# Task\n");
      commit = await tempRepository.CommitAsync(commit);
      if (index == 10)
      {
        tenth = commit;
      }
    }

    string tree = await tempRepository.TreeOfAsync(commit);
    (await tempRepository.FindAsync(tree, ("pr-head", tenth))).ShouldStartWith($"hit pr-head ancestor 10 {attested} ");
    (await tempRepository.FindAsync(tree, ("pr-head", commit)))
      .ShouldBe($"miss pr-head {commit}: no CI note for tree {tree}; pr-head: no CI note within 10 kanban-only ancestors");
  }

  public static async Task Walk_A_Commit_Reached_From_Two_Candidates_Once()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    string root = await tempRepository.CommitAsync(null);
    await tempRepository.WriteFileAsync("kanban/done/001-task/task.md", "# Task\n");
    string head = await tempRepository.CommitAsync(root);

    string result = await tempRepository.FindAsync(await tempRepository.TreeOfAsync(head), ("pr-head", head), ("parent 2", head));

    result.ShouldBe(
      $"miss pr-head {head}: no CI note for tree {await tempRepository.TreeOfAsync(head)}; pr-head: no CI note down to the root commit at ancestor 1");
  }

  public static async Task Prune_Only_Old_Remote_Package_Refs_Across_Trees()
  {
    using TempRepository tempRepository = await TempRepository.CreateAsync();
    await tempRepository.CheckPackageRetentionAsync();
  }

  private sealed class TempRepository : IDisposable
  {
    private const string NotesRef = "refs/notes/ganda-ci";
    private readonly string root;
    private readonly string helper;

    private TempRepository(string root, string helper)
    {
      this.root = root;
      this.helper = helper;
    }

    public static async Task<TempRepository> CreateAsync()
    {
      string root = Directory.CreateTempSubdirectory("ci-fast-path-tree-").FullName;
      string helper = Path.Combine(FindRepoRoot(), "scripts", "ci-fast-path-tree.ps1");
      TempRepository tempRepository = new(root, helper);
      await tempRepository.RunAsync("git", "init", "--quiet");
      await tempRepository.WriteFileAsync("source/lib/a.cs", "class A { }\n");
      await tempRepository.WriteFileAsync("readme.md", "# Repo\n");
      await tempRepository.WriteFileAsync("kanban/to-do/001-task/task.md", "# Task\n");
      return tempRepository;
    }

    public async Task CheckPackageRetentionAsync()
    {
      await RunAsync("git", "remote", "add", "origin", root);
      await RunAsync("git", "config", "uploadpack.allowFilter", "true");
      string tree = await WriteTreeAsync();
      string old = await RunAsync("pwsh", "-NoProfile", "-NonInteractive", "-Command",
        $"$env:GIT_COMMITTER_DATE='2020-01-01T00:00:00Z'; git commit-tree --no-gpg-sign -m old {tree}");
      string fresh = await CommitAsync(null);
      string current = new('c', 40);
      foreach (string name in new[] { new string('a', 40), new string('b', 40), current, "other" })
      {
        await RunAsync("git", "update-ref", $"refs/ci-packages/{name}", old);
      }

      await RunAsync("git", "update-ref", $"refs/ci-packages/{tree}", fresh);
      await RunAsync("git", "update-ref", NotesRef, old);
      await RunAsync("pwsh", "-NoProfile", "-NonInteractive", "-File",
        Path.Combine(FindRepoRoot(), "scripts", "prune-ci-packages.ps1"), "-CurrentTree", current);

      string refs = await RunAsync("git", "for-each-ref", "--format=%(refname)");
      refs.Split('\n', StringSplitOptions.TrimEntries).Order(StringComparer.Ordinal).ShouldBe(
        new[] { $"refs/ci-packages/{tree}", $"refs/ci-packages/{current}", "refs/ci-packages/other", NotesRef }.Order(StringComparer.Ordinal));
    }

    public async Task WriteFileAsync(string relativePath, string content)
    {
      string path = Path.Combine(root, relativePath);
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);
      await File.WriteAllTextAsync(path, content);
    }

    public Task MoveFileAsync(string fromPath, string toPath)
    {
      string target = Path.Combine(root, toPath);
      Directory.CreateDirectory(Path.GetDirectoryName(target)!);
      File.Move(Path.Combine(root, fromPath), target);
      return Task.CompletedTask;
    }

    public async Task<string> WriteTreeAsync()
    {
      await RunAsync("git", "add", "--all");
      return await RunAsync("git", "write-tree");
    }

    public async Task<string> CommitAsync(string? parent)
    {
      string tree = await WriteTreeAsync();
      return parent is null
        ? await RunAsync("git", "commit-tree", "--no-gpg-sign", "-m", "commit", tree)
        : await RunAsync("git", "commit-tree", "--no-gpg-sign", "-p", parent, "-m", "commit", tree);
    }

    public Task<string> TreeOfAsync(string commit) => RunAsync("git", "rev-parse", $"{commit}^{{tree}}");

    public async Task NoteAsync(string commit)
    {
      string tree = await TreeOfAsync(commit);
      await RunAsync("git", "notes", $"--ref={NotesRef}", "add", "-m", $"{{\"tree\":\"{tree}\"}}", tree);
    }

    public Task<string> FindAsync(string headTree, params (string Label, string Commit)[] candidates)
    {
      string list = string.Join(", ", candidates.Select(candidate => $"@{{ Label = '{candidate.Label}'; Commit = '{candidate.Commit}' }}"));
      return RunAsync(
        "pwsh", "-NoProfile", "-NonInteractive", "-Command",
        $". '{helper}'; $found = Find-AttestedTree -HeadTree '{headTree}' -Candidates @({list}) -NotesRef '{NotesRef}'; " +
        "if ($found.Tree) { \"hit $($found.Label) $($found.Tree)\" } else { \"miss $($found.Reasons -join '; ')\" }");
    }

    public Task<string> StripAsync(string tree) =>
      RunAsync("pwsh", "-NoProfile", "-NonInteractive", "-Command", $". '{helper}'; Get-TreeWithoutKanban '{tree}'");

    public Task<string> DifferenceAsync(string tree, string otherTree) =>
      RunAsync("pwsh", "-NoProfile", "-NonInteractive", "-Command", $". '{helper}'; Get-KanbanOnlyDifference '{tree}' '{otherTree}'");

    private async Task<string> RunAsync(string command, params string[] arguments)
    {
      CommandOutput commandOutput = await Shell.Builder(command)
        .WithArguments(arguments)
        .WithWorkingDirectory(root)
        .WithEnvironmentVariable("GIT_DIR", Path.Combine(root, ".git"))
        .WithEnvironmentVariable("GIT_WORK_TREE", root)
        .WithEnvironmentVariable("GIT_CONFIG_GLOBAL", "/dev/null")
        .WithEnvironmentVariable("GIT_CONFIG_NOSYSTEM", "1")
        .WithEnvironmentVariable("GIT_AUTHOR_NAME", "Test")
        .WithEnvironmentVariable("GIT_AUTHOR_EMAIL", "test@example.invalid")
        .WithEnvironmentVariable("GIT_COMMITTER_NAME", "Test")
        .WithEnvironmentVariable("GIT_COMMITTER_EMAIL", "test@example.invalid")
        .WithNoValidation()
        .CaptureAsync();
      commandOutput.ExitCode.ShouldBe(0, $"{command} {string.Join(' ', arguments)} failed: {commandOutput.Stderr}");
      return commandOutput.Stdout.Trim();
    }

    public void Dispose() => Directory.Delete(root, recursive: true);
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
