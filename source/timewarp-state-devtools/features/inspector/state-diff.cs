#region Purpose
// Structural diff of two state snapshots.
#endregion

#region Design
// Walks JsonNode trees. Objects match by property name, arrays by index.
// Equal subtrees are omitted. A truncated side is not parsed; the result records which side was truncated.
// Missing previous JSON is an initial snapshot: every node is added.
// No reflection. Paths have the same shape as StateTree; the inspector keys diff expansion separately.
// Compare takes the previous snapshot (beforeJson) and the selected one (afterJson). Null or empty beforeJson
// means there is no earlier snapshot; null or empty afterJson means the span had none. beforeTruncated and
// afterTruncated say that a payload was cut. rootName is the state type name and becomes the root path.
// Result.BeforeTruncated and Result.AfterTruncated are set together with Status.Truncated. Result.Nodes is
// empty unless Status is Changes. Result.Raw is the selected snapshot text, or empty when there was none.
// Result.Initial is true when there was no earlier snapshot and the selected JSON is entirely added.
// Node.ValueKind is the scalar colour, and is null when the two sides have different kinds.
// ChangeKind.Added is a node present only in the selected snapshot; ChangeKind.Removed is a node present
// only in the previous snapshot.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public static class StateDiff
{
  public static Result Compare
  (
    string? beforeJson,
    bool beforeTruncated,
    string? afterJson,
    bool afterTruncated,
    string rootName
  )
  {
    ArgumentException.ThrowIfNullOrEmpty(rootName);
    if (string.IsNullOrEmpty(afterJson))
    {
      return new Result(Status.NoSnapshot, [], "", initial: false);
    }

    if (beforeTruncated || afterTruncated)
    {
      return new Result(Status.Truncated, [], afterJson, initial: false, beforeTruncated, afterTruncated);
    }

    JsonNode? jsonNode;
    try
    {
      jsonNode = JsonNode.Parse(afterJson);
    }
    catch (JsonException)
    {
      return new Result(Status.Unparsed, [], afterJson, initial: false);
    }

    if (string.IsNullOrEmpty(beforeJson))
    {
      Node node = Added(rootName, rootName, jsonNode);
      return new Result(Status.Changes, [node], afterJson, initial: true);
    }

    JsonNode? beforeNodeJsonNode;
    try
    {
      beforeNodeJsonNode = JsonNode.Parse(beforeJson);
    }
    catch (JsonException)
    {
      return new Result(Status.Unparsed, [], afterJson, initial: false);
    }

    Node? diffNode = DiffPresent(rootName, rootName, beforeNodeJsonNode, jsonNode);
    if (diffNode is null)
    {
      return new Result(Status.NoChange, [], afterJson, initial: false);
    }

    return new Result(Status.Changes, [diffNode], afterJson, initial: false);
  }

  private static Node? DiffPresent(string name, string path, JsonNode? jsonNode, JsonNode? afterJsonNode)
  {
    if (JsonNode.DeepEquals(jsonNode, afterJsonNode))
    {
      return null;
    }

    if (jsonNode is JsonObject jsonObject && afterJsonNode is JsonObject afterObjectJsonObject)
    {
      List<Node> children = DiffObjects(path, jsonObject, afterObjectJsonObject);
      if (children.Count == 0)
      {
        return null;
      }

      return Branch(name, path, ChangeKind.Nested, children);
    }

    if (jsonNode is JsonArray jsonArray && afterJsonNode is JsonArray afterArrayJsonArray)
    {
      List<Node> children = DiffArrays(path, jsonArray, afterArrayJsonArray);
      if (children.Count == 0)
      {
        return null;
      }

      return Branch(name, path, ChangeKind.Nested, children);
    }

    (string beforeText, StateTree.ValueKind valueKind) = StateTree.Describe(jsonNode);
    (string afterText, StateTree.ValueKind afterKindValueKind) = StateTree.Describe(afterJsonNode);
    return new Node
    {
      Name = name,
      Path = path,
      Kind = ChangeKind.Changed,
      BeforeText = beforeText,
      AfterText = afterText,
      ValueKind = valueKind == afterKindValueKind ? afterKindValueKind : null
    };
  }

  private static List<Node> DiffObjects(string path, JsonObject jsonObject, JsonObject afterJsonObject)
  {
    List<string> keys = [];
    foreach (KeyValuePair<string, JsonNode?> keyValuePair in jsonObject)
    {
      keys.Add(keyValuePair.Key);
    }

    foreach (KeyValuePair<string, JsonNode?> pairKeyValuePair in afterJsonObject)
    {
      if (!jsonObject.ContainsKey(pairKeyValuePair.Key))
      {
        keys.Add(pairKeyValuePair.Key);
      }
    }

    keys.Sort(StringComparer.Ordinal);
    List<Node> children = [];
    foreach (string key in keys)
    {
      string childPath = path + "." + key;
      bool inBefore = jsonObject.ContainsKey(key);
      bool inAfter = afterJsonObject.ContainsKey(key);
      if (inBefore && !inAfter)
      {
        children.Add(Removed(key, childPath, jsonObject[key]));
        continue;
      }

      if (!inBefore && inAfter)
      {
        children.Add(Added(key, childPath, afterJsonObject[key]));
        continue;
      }

      Node? node = DiffPresent(key, childPath, jsonObject[key], afterJsonObject[key]);
      if (node is not null)
      {
        children.Add(node);
      }
    }

    return children;
  }

  private static List<Node> DiffArrays(string path, JsonArray jsonArray, JsonArray afterJsonArray)
  {
    int count = Math.Max(jsonArray.Count, afterJsonArray.Count);
    List<Node> children = [];
    for (int index = 0; index < count; index++)
    {
      string label = index.ToString(CultureInfo.InvariantCulture);
      string childPath = path + "[" + label + "]";
      if (index >= jsonArray.Count)
      {
        children.Add(Added(label, childPath, afterJsonArray[index]));
        continue;
      }

      if (index >= afterJsonArray.Count)
      {
        children.Add(Removed(label, childPath, jsonArray[index]));
        continue;
      }

      Node? node = DiffPresent(label, childPath, jsonArray[index], afterJsonArray[index]);
      if (node is not null)
      {
        children.Add(node);
      }
    }

    return children;
  }

  private static Node Added(string name, string path, JsonNode? jsonNode) =>
    Shape(name, path, ChangeKind.Added, jsonNode, removed: false);

  private static Node Removed(string name, string path, JsonNode? jsonNode) =>
    Shape(name, path, ChangeKind.Removed, jsonNode, removed: true);

  private static Node Shape(string name, string path, ChangeKind changeKind, JsonNode? jsonNode, bool removed)
  {
    if (jsonNode is JsonObject jsonObject)
    {
      List<string> keys = [];
      foreach (KeyValuePair<string, JsonNode?> keyValuePair in jsonObject)
      {
        keys.Add(keyValuePair.Key);
      }

      keys.Sort(StringComparer.Ordinal);
      List<Node> children = new(keys.Count);
      foreach (string key in keys)
      {
        children.Add(Shape(key, path + "." + key, changeKind, jsonObject[key], removed));
      }

      return Branch(name, path, changeKind, children);
    }

    if (jsonNode is JsonArray jsonArray)
    {
      List<Node> children = new(jsonArray.Count);
      for (int index = 0; index < jsonArray.Count; index++)
      {
        string label = index.ToString(CultureInfo.InvariantCulture);
        children.Add(Shape(label, path + "[" + label + "]", changeKind, jsonArray[index], removed));
      }

      return Branch(name, path, changeKind, children);
    }

    (string text, StateTree.ValueKind valueKind) = StateTree.Describe(jsonNode);
    return new Node
    {
      Name = name,
      Path = path,
      Kind = changeKind,
      BeforeText = removed ? text : null,
      AfterText = removed ? null : text,
      ValueKind = valueKind
    };
  }

  private static Node Branch(string name, string path, ChangeKind changeKind, List<Node> children) =>
    new()
    {
      Name = name,
      Path = path,
      Kind = changeKind,
      Children = children
    };

  public sealed class Result
  {
    public Result
    (
      Status status,
      IReadOnlyList<Node> nodes,
      string raw,
      bool initial,
      bool beforeTruncated = false,
      bool afterTruncated = false
    )
    {
      BeforeTruncated = beforeTruncated;
      AfterTruncated = afterTruncated;
      Status = status;
      Nodes = nodes;
      Raw = raw;
      Initial = initial;
    }

    public bool BeforeTruncated { get; }

    public bool AfterTruncated { get; }

    public Status Status { get; }

    public IReadOnlyList<Node> Nodes { get; }

    public string Raw { get; }

    public bool Initial { get; }
  }

  public enum Status
  {
    NoSnapshot = 0,

    Truncated = 1,

    NoChange = 2,

    Changes = 3,

    Unparsed = 4
  }

  public sealed class Node
  {
    public required string Name { get; init; }

    public required string Path { get; init; }

    [TypeStemIdentifier("Kind is the discriminator of a diff node; ChangeKind already names the role.")]
    public required ChangeKind Kind { get; init; }

    public string? BeforeText { get; init; }

    public string? AfterText { get; init; }

    public StateTree.ValueKind? ValueKind { get; init; }

    public IReadOnlyList<Node> Children { get; init; } = [];
  }

  public enum ChangeKind
  {
    Added = 0,

    Removed = 1,

    Changed = 2,

    Nested = 3
  }
}
