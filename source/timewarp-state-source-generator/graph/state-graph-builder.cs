#region Purpose
// The one State graph builder: merges the extractors' facts and the clone plan into a StateGraph.
#endregion

#region Design
// The only builder (task 140 lesson: do not copy Mediator's two graph builders). Analyzers do not build a graph.
// They share the per-symbol rules instead (facts/, linked as source).
// Build is pure and deterministic:
// - Dispatch methods, [Reducer] handlers and persistence loads keep fact order (syntax tree, then node order). Each one is emitted per item.
// - Catalog entries keep fact order. CatalogEmitter sorts them by name, as the old generator did.
// - Diagnostics: action failures, then persistence failures, in fact order. Clone diagnostics stay in the clone plan.
// - Manifest: states from StateFacts plus any state an action names (an abstract state's action sets still show).
//   Persistence attaches only to states already present. A [PersistentState] class that is not a state is no state.
//   States and actions are sorted by type name, ordinal. Null when the manifest attribute is unavailable or there is
//   no state, so nothing is emitted.
// Declared actions (task 160) arrive in the same action list after the source ones; Distinct drops a declared fact
// whose action type is already present.
// A state declared twice (partial declarations each with a base list) is reported once by the extractor. Build
// still de-duplicates by key, defensively.

// One fact per action type. Source facts come first (the generator appends declared facts), so a source action
// wins over a declaration of the same type, and a request declared twice keeps its first declaration.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class StateGraphBuilder
{
  public static StateGraph Build
  (
    ImmutableArray<ActionFact> actions,
    ImmutableArray<PersistenceFact> persistence,
    ImmutableArray<StateFact> states,
    AssemblyFact assemblyFact,
    ClonePlanResult clonePlanResult
  )
  {
    string namespaceName = CatalogEmitter.GetNamespace(assemblyFact.AssemblyName);
    actions = Distinct(actions);

    List<GeneratorDiagnosticInfo> diagnostics = [];
    diagnostics.AddRange(actions.Where(actionFact => actionFact.GeneratorDiagnosticInfo is not null).Select(actionFact => actionFact.GeneratorDiagnosticInfo!));
    diagnostics.AddRange(persistence.Where(persistenceFact => persistenceFact.GeneratorDiagnosticInfo is not null).Select(persistenceFact => persistenceFact.GeneratorDiagnosticInfo!));

    return new StateGraph
    (
      DispatchMethodsEquatableArray: new EquatableArray<ActionSetMethodModel>(actions.Where(actionFact => actionFact.ActionSetMethodModel is not null).Select(actionFact => actionFact.ActionSetMethodModel!)),
      ReducerHandlersEquatableArray: new EquatableArray<ReducerHandlerModel>(actions.Where(actionFact => actionFact.ReducerHandlerModel is not null).Select(actionFact => actionFact.ReducerHandlerModel!)),
      PersistenceLoadsEquatableArray: new EquatableArray<PersistenceModel>(persistence.Where(persistenceFact => persistenceFact.PersistenceModel is not null).Select(persistenceFact => persistenceFact.PersistenceModel!)),
      CatalogModel: new CatalogModel(namespaceName, new EquatableArray<CatalogEntryModel>(actions.Where(actionFact => actionFact.CatalogEntryModel is not null).Select(actionFact => actionFact.CatalogEntryModel!))),
      ManifestModel: assemblyFact.ManifestAvailable ? BuildManifest(namespaceName, assemblyFact.AssemblyName ?? string.Empty, actions, persistence, states) : null,
      ClonePlanResult: clonePlanResult,
      DiagnosticsEquatableArray: new EquatableArray<GeneratorDiagnosticInfo>(diagnostics)
    );
  }

  private static ManifestModel? BuildManifest
  (
    string namespaceName,
    string assemblyName,
    ImmutableArray<ActionFact> actions,
    ImmutableArray<PersistenceFact> persistence,
    ImmutableArray<StateFact> states
  )
  {
    Dictionary<string, (string Name, string Clone)> stateRows = new(StringComparer.Ordinal);
    foreach (StateFact stateFact in states)
    {
      if (!stateRows.ContainsKey(stateFact.Key)) stateRows.Add(stateFact.Key, (stateFact.Name, stateFact.CloneKind));
    }

    Dictionary<string, List<ManifestActionModel>> actionRows = new(StringComparer.Ordinal);
    foreach (ActionFact actionFact in actions)
    {
      if (!stateRows.ContainsKey(actionFact.StateKey))
        stateRows.Add(actionFact.StateKey, (SimpleName(actionFact.StateKey), "generated"));

      if (!actionRows.TryGetValue(actionFact.StateKey, out List<ManifestActionModel>? rows))
        actionRows.Add(actionFact.StateKey, rows = []);
      rows.Add(actionFact.ManifestActionModel);
    }

    if (stateRows.Count == 0) return null;

    Dictionary<string, string?> persistentRows = new(StringComparer.Ordinal);
    foreach (PersistenceFact persistenceFact in persistence)
    {
      if (stateRows.ContainsKey(persistenceFact.StateKey) && !persistentRows.ContainsKey(persistenceFact.StateKey))
        persistentRows.Add(persistenceFact.StateKey, persistenceFact.Method ?? "unknown");
    }

    List<ManifestStateModel> rowsOut = stateRows
      .OrderBy(keyValuePair => keyValuePair.Key, StringComparer.Ordinal)
      .Select(keyValuePair => new ManifestStateModel
      (
        keyValuePair.Key,
        keyValuePair.Value.Name,
        persistentRows.TryGetValue(keyValuePair.Key, out string? method) ? method : null,
        keyValuePair.Value.Clone,
        new EquatableArray<ManifestActionModel>
        (
          actionRows.TryGetValue(keyValuePair.Key, out List<ManifestActionModel>? rows)
            ? rows.OrderBy(manifestActionModel => manifestActionModel.Type, StringComparer.Ordinal)
            : []
        )
      ))
      .ToList();

    return new ManifestModel(namespaceName, assemblyName, new EquatableArray<ManifestStateModel>(rowsOut));
  }

  private static ImmutableArray<ActionFact> Distinct(ImmutableArray<ActionFact> actions)
  {
    HashSet<string> types = new(StringComparer.Ordinal);
    ImmutableArray<ActionFact>.Builder builder = ImmutableArray.CreateBuilder<ActionFact>(actions.Length);
    foreach (ActionFact actionFact in actions)
    {
      bool first = types.Add(actionFact.ManifestActionModel.Type);
      if (first || actionFact.ManifestActionModel.Origin == ManifestActionModel.SourceOrigin) builder.Add(actionFact);
    }

    return builder.Count == actions.Length ? actions : builder.ToImmutable();
  }

  private static string SimpleName(string key)
  {
    int index = Math.Max(key.LastIndexOf('.'), key.LastIndexOf('+'));
    return index < 0 ? key : key.Substring(index + 1);
  }
}
