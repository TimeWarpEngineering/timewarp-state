#region Purpose
// Proves StateTree turns snapshot JSON into a stable collapsible model and refuses truncated text.
#endregion

#region Design
// Calls StateTree.Parse directly. No component host: the DevTools tests stay on Fixie.
#endregion

namespace TimeWarp.State.DevTools.Tests;

public class StateTree_Should
{
  public static void BuildAnObjectTreeWithOrderedKeysTypedScalarsAndArrayPaths()
  {
    StateTree.Document document = StateTree.Parse
    (
      """{"z":1,"a":"hi","b":true,"c":null,"items":[2]}""",
      truncated: false,
      rootName: "CounterState"
    );

    document.Parsed.ShouldBeTrue();
    document.Truncated.ShouldBeFalse();
    StateTree.Branch branch = document.RootNode.ShouldBeOfType<StateTree.Branch>();
    branch.Path.ShouldBe("CounterState");
    branch.Array.ShouldBeFalse();
    branch.Children.Select(child => child.Name).ShouldBe(["a", "b", "c", "items", "z"]);

    StateTree.Scalar scalar = branch.Children[0].ShouldBeOfType<StateTree.Scalar>();
    scalar.Text.ShouldBe("hi");
    scalar.KindValueKind.ShouldBe(StateTree.ValueKind.String);
    scalar.Path.ShouldBe("CounterState.a");

    branch.Children[1].ShouldBeOfType<StateTree.Scalar>().KindValueKind.ShouldBe(StateTree.ValueKind.Boolean);
    branch.Children[2].ShouldBeOfType<StateTree.Scalar>().KindValueKind.ShouldBe(StateTree.ValueKind.Null);
    branch.Children[4].ShouldBeOfType<StateTree.Scalar>().KindValueKind.ShouldBe(StateTree.ValueKind.Number);

    StateTree.Branch itemsBranch = branch.Children[3].ShouldBeOfType<StateTree.Branch>();
    itemsBranch.Array.ShouldBeTrue();
    itemsBranch.Path.ShouldBe("CounterState.items");
    StateTree.Scalar itemScalar = itemsBranch.Children.ShouldHaveSingleItem().ShouldBeOfType<StateTree.Scalar>();
    itemScalar.Path.ShouldBe("CounterState.items[0]");
    itemScalar.Text.ShouldBe("2");
  }

  public static void ParseAJsonNullRootAsANullScalar()
  {
    StateTree.Document document = StateTree.Parse("null", truncated: false, rootName: "CounterState");
    document.Parsed.ShouldBeTrue();
    StateTree.Scalar scalar = document.RootNode.ShouldBeOfType<StateTree.Scalar>();
    scalar.KindValueKind.ShouldBe(StateTree.ValueKind.Null);
    scalar.Text.ShouldBe("null");
  }

  public static void KeepTheTruncationFlagAndRefuseToParse()
  {
    const string json = """{"count":1}""";
    StateTree.Document document = StateTree.Parse(json, truncated: true, rootName: "CounterState");
    document.Parsed.ShouldBeFalse();
    document.Truncated.ShouldBeTrue();
    document.RootNode.ShouldBeNull();
    document.Raw.ShouldBe(json);
  }

  public static void RefuseEmptyAndInvalidJson()
  {
    StateTree.Parse(null, truncated: false, rootName: "CounterState").Parsed.ShouldBeFalse();
    StateTree.Parse("", truncated: false, rootName: "CounterState").Parsed.ShouldBeFalse();
    StateTree.Document document = StateTree.Parse("{", truncated: false, rootName: "CounterState");
    document.Parsed.ShouldBeFalse();
    document.Truncated.ShouldBeFalse();
    document.Raw.ShouldBe("{");
  }
}
