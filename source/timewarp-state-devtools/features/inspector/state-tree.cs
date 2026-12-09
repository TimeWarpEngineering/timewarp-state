#region Purpose
// Builds a collapsible JSON tree from a snapshot string.
#endregion

#region Design
// System.Text.Json.Nodes only: no reflection and no reference to TimeWarp.State.Telemetry.
// A truncated payload is not parsed; the caller shows the raw text and the truncated marker.
// Object keys are ordered with StringComparer.Ordinal so the tree is stable across renders.
// Parse reads json into a tree rooted at rootName, the display name and path of the root node. Null json is
// treated as empty. When truncated is true the payload is returned unparsed.
// Document.Raw is the snapshot text, kept when parsing was refused. Document.Parsed is true when RootNode was
// built from JSON, and RootNode is null when Parsed is false. Document.Truncated is true when the caller
// flagged the payload as truncated. Branch.Array is true when the node is a JSON array.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

public static class StateTree
{
  public static Document Parse(string? json, bool truncated, string rootName)
  {
    ArgumentException.ThrowIfNullOrEmpty(rootName);
    string raw = json ?? "";
    if (truncated || raw.Length == 0)
    {
      return new Document(parsed: false, truncated: truncated, raw: raw, node: null);
    }

    try
    {
      JsonNode? jsonNode = JsonNode.Parse(raw);
      return new Document(parsed: true, truncated: false, raw: raw, node: Build(rootName, rootName, jsonNode));
    }
    catch (JsonException)
    {
      return new Document(parsed: false, truncated: false, raw: raw, node: null);
    }
  }

  internal static (string Text, ValueKind Kind) Describe(JsonNode? jsonNode)
  {
    if (jsonNode is null)
    {
      return ("null", ValueKind.Null);
    }

    if (jsonNode is not JsonValue)
    {
      return (jsonNode.ToJsonString(), ValueKind.String);
    }

    string raw = jsonNode.ToJsonString();
    if (raw == "null")
    {
      return ("null", ValueKind.Null);
    }

    if (raw == "true" || raw == "false")
    {
      return (raw, ValueKind.Boolean);
    }

    if (raw.Length >= 2 && raw[0] == '"')
    {
      try
      {
        return (jsonNode.GetValue<string>(), ValueKind.String);
      }
      catch (InvalidOperationException)
      {
        return (raw, ValueKind.String);
      }
    }

    return (raw, ValueKind.Number);
  }

  private static Node Build(string name, string path, JsonNode? jsonNode)
  {
    if (jsonNode is JsonObject jsonObject)
    {
      return new Branch
      {
        Name = name,
        Path = path,
        Array = false,
        Children = ObjectChildren(path, jsonObject)
      };
    }

    if (jsonNode is JsonArray jsonArray)
    {
      return new Branch
      {
        Name = name,
        Path = path,
        Array = true,
        Children = ArrayChildren(path, jsonArray)
      };
    }

    (string text, ValueKind valueKind) = Describe(jsonNode);
    return new Scalar
    {
      Name = name,
      Path = path,
      Text = text,
      Kind = valueKind
    };
  }

  private static List<Node> ObjectChildren(string path, JsonObject jsonObject)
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
      children.Add(Build(key, path + "." + key, jsonObject[key]));
    }

    return children;
  }

  private static List<Node> ArrayChildren(string path, JsonArray jsonArray)
  {
    List<Node> children = new(jsonArray.Count);
    for (int index = 0; index < jsonArray.Count; index++)
    {
      string label = index.ToString(CultureInfo.InvariantCulture);
      children.Add(Build(label, path + "[" + label + "]", jsonArray[index]));
    }

    return children;
  }

  public sealed class Document
  {
    public Document(bool parsed, bool truncated, string raw, Node? node)
    {
      Parsed = parsed;
      Truncated = truncated;
      Raw = raw;
      RootNode = node;
    }

    public bool Parsed { get; }

    public bool Truncated { get; }

    public string Raw { get; }

    public Node? RootNode { get; }
  }

  public abstract class Node
  {
    public required string Name { get; init; }

    public required string Path { get; init; }
  }

  public sealed class Branch : Node
  {
    public bool Array { get; init; }

    public IReadOnlyList<Node> Children { get; init; } = [];
  }

  public sealed class Scalar : Node
  {
    public required string Text { get; init; }

    [TypeStemIdentifier("Kind is the discriminator of a scalar node; ValueKind already names the role.")]
    public required ValueKind Kind { get; init; }
  }

  public enum ValueKind
  {
    String = 0,

    Number = 1,

    Boolean = 2,

    Null = 3
  }
}
