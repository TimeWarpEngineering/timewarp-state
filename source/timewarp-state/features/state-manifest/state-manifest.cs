#region Purpose
// Public reader for the generated State manifest: the states an assembly declares, and their actions, known up front
// (before any action runs), for DevTools, startup checks and tooling.
#endregion

#region Design
// The document is the JSON the State generator's ManifestEmitter writes (Version 1). Parsing uses JsonDocument, not a
// serializer, so it needs no reflection and no JsonSerializerContext and stays AOT and trim safe.
// FromAssembly reads the StateManifestAttribute instance. An assembly without states has none and returns null.
// Version handling: a document with a higher version than CurrentVersion still parses the fields this reader knows.
// Unknown fields are ignored, so the generator can add facts without breaking older readers. Array items that are
// not objects are skipped.
// Type names are runtime Type.FullName strings (nested types joined with '+'). Name is Type.Name, the value
// TimeWarp.State.Telemetry puts in timewarp.state.state_type. An action's Name is the timewarp.state.action value.
// An action's origin, handler and response (task 160) are init properties, not positional parameters, so the record's
// constructor and deconstruction stay as they were. A document written before task 160 has no origin: "source".

// Reads the generated manifest of assembly, or null when it declares no state.
// An assembly compiled with TimeWarp.State's source generator.
// Parses a manifest document.
// The JSON from StateManifestAttribute.Json.
// The document is not valid JSON.
// The document is not a State manifest.
// Items that are not JSON objects are skipped, so String and Boolean only ever read object properties and Parse
// throws nothing beyond its documented JsonException and FormatException.
// A state in a StateManifest.
// Runtime Type.FullName of the state.
// Type.Name of the state, the timewarp.state.state_type span tag value.
// SessionStorage or LocalStorage for a [PersistentState] state, otherwise null.
// generated when the source generator clones the state, cloneable when it implements ICloneable.
// Actions nested in the state's action sets, ordered by type name.
// An action in a StateManifestState.
// Runtime Type.FullName of the action.
// Nested name below the state, for example AddActionSet.Action: the timewarp.state.action span tag value.
// The state method that sends the action, generated or hand-written, or null when there is none.
// The method's parameters, in order.
// The action catalog name when the action is [CatalogAction], otherwise null.
// True when the action is [TrackAction].
// True when another source generator emits the action (Origin is declared).
// A parameter of a StateManifestAction method.
// Parameter name, as the action catalog uses it.
// CLR type name, for example int or System.Guid.
// Default value source text, or null when the parameter is required.
// True when the caller must supply a value.
#endregion

namespace TimeWarp.State;

public sealed class StateManifest
{
  public const int CurrentVersion = 1;

  private StateManifest(int version, string assemblyName, IReadOnlyList<StateManifestState> states, string json)
  {
    Version = version;
    AssemblyName = assemblyName;
    States = states;
    Json = json;
  }

  public int Version { get; }

  public string AssemblyName { get; }

  public IReadOnlyList<StateManifestState> States { get; }

  public string Json { get; }

  public static StateManifest? FromAssembly(Assembly assembly)
  {
    ArgumentNullException.ThrowIfNull(assembly);
    StateManifestAttribute? stateManifestAttribute = assembly.GetCustomAttribute<StateManifestAttribute>();
    return stateManifestAttribute is null ? null : Parse(stateManifestAttribute.Json);
  }

  public static StateManifest Parse(string json)
  {
    ArgumentNullException.ThrowIfNull(json);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement root = jsonDocument.RootElement;
    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out JsonElement version) || version.ValueKind != JsonValueKind.Number)
    {
      throw new FormatException("A State manifest is a JSON object with a numeric \"version\".");
    }

    List<StateManifestState> states = [];
    foreach (JsonElement state in Array(root, "states"))
    {
      List<StateManifestAction> actions = [];
      foreach (JsonElement action in Array(state, "actions"))
      {
        List<StateManifestParameter> parameters = [];
        foreach (JsonElement parameter in Array(action, "parameters"))
        {
          parameters.Add
          (
            new StateManifestParameter
            (
              String(parameter, "name") ?? "",
              String(parameter, "type") ?? "",
              String(parameter, "default"),
              Boolean(parameter, "required")
            )
          );
        }

        actions.Add
        (
          new StateManifestAction
          (
            String(action, "type") ?? "",
            String(action, "name") ?? "",
            String(action, "method"),
            parameters,
            String(action, "catalog"),
            Boolean(action, "tracked")
          )
          {
            Origin = String(action, "origin") ?? StateManifestAction.SourceOrigin,
            Handler = String(action, "handler"),
            Response = String(action, "response")
          }
        );
      }

      states.Add
      (
        new StateManifestState
        (
          String(state, "type") ?? "",
          String(state, "name") ?? "",
          String(state, "persistent"),
          String(state, "clone") ?? "",
          actions
        )
      );
    }

    return new StateManifest(version.GetInt32(), String(root, "assembly") ?? "", states, json);
  }

  private static IEnumerable<JsonElement> Array(JsonElement element, string name) =>
    element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Array
      ? value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object).ToArray()
      : [];

  private static string? String(JsonElement element, string name) =>
    element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

  private static bool Boolean(JsonElement element, string name) =>
    element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;
}

public sealed record StateManifestState
(
  string Type,
  string Name,
  string? Persistent,
  string CloneKind,
  IReadOnlyList<StateManifestAction> Actions
);

public sealed record StateManifestAction
(
  string Type,
  string Name,
  string? Method,
  IReadOnlyList<StateManifestParameter> Parameters,
  string? CatalogName,
  bool Tracked
)
{
  public const string SourceOrigin = "source";

  public const string DeclaredOrigin = "declared";

  public string Origin { get; init; } = SourceOrigin;

  public string? Handler { get; init; }

  public string? Response { get; init; }

  public bool IsDeclared => Origin == DeclaredOrigin;
}

public sealed record StateManifestParameter
(
  string Name,
  string Type,
  string? Default,
  bool Required
);
