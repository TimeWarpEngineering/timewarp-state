#region Purpose
// Proves StateDiff reports add, remove, change, nested, and array edits, and the no-snapshot cases.
#endregion

#region Design
// Compares JSON strings. Truncated and unparsed payloads stay unparsed so the UI can show raw text.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class StateDiff_Should
{
  public static void ReportNoSnapshotWhenTheSelectedSpanHasNone()
  {
    StateDiff.Result result = StateDiff.Compare("{}", beforeTruncated: false, afterJson: null, afterTruncated: false, rootName: "CounterState");
    result.Status.ShouldBe(StateDiff.Status.NoSnapshot);
    result.Nodes.ShouldBeEmpty();
    result.Initial.ShouldBeFalse();
  }

  public static void KeepTruncationAndSkipTheTree()
  {
    const string after = """{"count":1}""";
    StateDiff.Result result = StateDiff.Compare("{}", beforeTruncated: false, after, afterTruncated: true, rootName: "CounterState");
    result.Status.ShouldBe(StateDiff.Status.Truncated);
    result.Raw.ShouldBe(after);
    result.Nodes.ShouldBeEmpty();

    StateDiff.Compare(after, beforeTruncated: true, """{"count":2}""", afterTruncated: false, rootName: "CounterState")
      .Status.ShouldBe(StateDiff.Status.Truncated);
  }

  public static void ReportUnparsedJsonOnEitherSide()
  {
    StateDiff.Compare("{}", false, "{", false, "CounterState").Status.ShouldBe(StateDiff.Status.Unparsed);
    StateDiff.Compare("{", false, "{}", false, "CounterState").Status.ShouldBe(StateDiff.Status.Unparsed);
  }

  public static void TreatAMissingPreviousSnapshotAsAnAddedTree()
  {
    StateDiff.Result result = StateDiff.Compare
    (
      beforeJson: null,
      beforeTruncated: false,
      afterJson: """{"count":1}""",
      afterTruncated: false,
      rootName: "CounterState"
    );

    result.Status.ShouldBe(StateDiff.Status.Changes);
    result.Initial.ShouldBeTrue();
    StateDiff.Node node = result.Nodes.ShouldHaveSingleItem();
    node.KindChangeKind.ShouldBe(StateDiff.ChangeKind.Added);
    StateDiff.Node countNode = node.Children.ShouldHaveSingleItem();
    countNode.Name.ShouldBe("count");
    countNode.KindChangeKind.ShouldBe(StateDiff.ChangeKind.Added);
    countNode.AfterText.ShouldBe("1");
    countNode.Path.ShouldBe("CounterState.count");
  }

  public static void ReportNoChangeWhenObjectsAreEqualIncludingKeyOrder()
  {
    StateDiff.Result result = StateDiff.Compare
    (
      """{"b":1,"a":2}""",
      false,
      """{"a":2,"b":1}""",
      false,
      "CounterState"
    );
    result.Status.ShouldBe(StateDiff.Status.NoChange);
    result.Nodes.ShouldBeEmpty();
  }

  public static void ReportAddedRemovedChangedNestedAndArrayEdits()
  {
    string before = """{"keep":1,"gone":2,"nested":{"x":1,"y":2},"list":[1,2]}""";
    string after = """{"keep":1,"added":3,"nested":{"x":9,"y":2},"list":[1,4,5]}""";
    StateDiff.Result result = StateDiff.Compare(before, false, after, false, "CounterState");

    result.Status.ShouldBe(StateDiff.Status.Changes);
    result.Initial.ShouldBeFalse();
    StateDiff.Node node = result.Nodes.ShouldHaveSingleItem();
    node.KindChangeKind.ShouldBe(StateDiff.ChangeKind.Nested);
    node.Children.Select(child => child.Name).ShouldBe(["added", "gone", "list", "nested"]);

    node.Children[0].KindChangeKind.ShouldBe(StateDiff.ChangeKind.Added);
    node.Children[0].AfterText.ShouldBe("3");
    node.Children[1].KindChangeKind.ShouldBe(StateDiff.ChangeKind.Removed);
    node.Children[1].BeforeText.ShouldBe("2");

    StateDiff.Node listNode = node.Children[2];
    listNode.KindChangeKind.ShouldBe(StateDiff.ChangeKind.Nested);
    listNode.Children.Select(child => child.Name).ShouldBe(["1", "2"]);
    listNode.Children[0].KindChangeKind.ShouldBe(StateDiff.ChangeKind.Changed);
    listNode.Children[0].BeforeText.ShouldBe("2");
    listNode.Children[0].AfterText.ShouldBe("4");
    listNode.Children[0].Path.ShouldBe("CounterState.list[1]");
    listNode.Children[1].KindChangeKind.ShouldBe(StateDiff.ChangeKind.Added);
    listNode.Children[1].AfterText.ShouldBe("5");
    listNode.Children[1].Path.ShouldBe("CounterState.list[2]");

    StateDiff.Node nestedNode = node.Children[3];
    nestedNode.KindChangeKind.ShouldBe(StateDiff.ChangeKind.Nested);
    StateDiff.Node changedNode = nestedNode.Children.ShouldHaveSingleItem();
    changedNode.Name.ShouldBe("x");
    changedNode.KindChangeKind.ShouldBe(StateDiff.ChangeKind.Changed);
    changedNode.BeforeText.ShouldBe("1");
    changedNode.AfterText.ShouldBe("9");
    changedNode.Path.ShouldBe("CounterState.nested.x");
  }
}
