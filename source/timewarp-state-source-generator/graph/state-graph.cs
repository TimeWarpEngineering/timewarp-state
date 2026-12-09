#region Purpose
// The equatable State graph and the facts it is built from. Every emitter reads the graph; nothing in it holds a
// symbol, a syntax node or a Location.
#endregion

#region Design
// Facts are what the extractors produce per syntax node (ActionFact, PersistenceFact, StateFact) or per compilation
// (AssemblyFact, ClonePlanResult). StateGraphBuilder.Build merges them once into a StateGraph. Emitters are pure
// functions of graph parts, so the generator can project each part into its own pipeline step and the incremental
// driver compares parts by value: an edit that changes one action re-emits that action's method, not every file.
// Success models carry no location (task 141): an edit above an action in the same file leaves its fact equal.
// Failures carry an equatable LocationInfo, re-joined to the current tree when reported.
// ClonePlanResult keeps Diagnostic values. Their locations point into the compilation the plan came from, and
// Diagnostic equality compares descriptor, location and arguments, so an equal plan compares equal.
// Declared actions (task 160) are ActionFacts too, from DeclaredActionExtractor: Origin "declared", the handler and
// response from the declaration, no [Reducer] handler and no diagnostic. The builder keeps one fact per action type,
// source first, so a declared request also written in source (or declared twice) yields one method and one row.
// StateKey is StateSymbolFacts.FullMetadataName, the runtime Type.FullName shape, so the manifest can join facts by
// state and DevTools can join manifest entries to live types.

// One nested *ActionSet.Action: its dispatch method or failure, catalog entry, manifest entry, and the
// [Reducer] handler when one is emitted.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed record ActionFact
(
  string StateKey,
  ActionSetMethodModel? ActionSetMethodModel,
  GeneratorDiagnosticInfo? GeneratorDiagnosticInfo,
  CatalogEntryModel? CatalogEntryModel,
  ManifestActionModel ManifestActionModel,
  ReducerHandlerModel? ReducerHandlerModel
);

internal sealed record PersistenceFact
(
  PersistenceModel? PersistenceModel,
  GeneratorDiagnosticInfo? GeneratorDiagnosticInfo,
  string StateKey,
  string? Method
);

internal sealed record StateFact
(
  string Key,
  string Name,
  string CloneKind
);

internal sealed record AssemblyFact
(
  string? AssemblyName,
  bool ManifestAvailable
);

internal sealed record ClonePlanResult(string? Source, EquatableArray<Diagnostic> DiagnosticsEquatableArray)
{
  public static readonly ClonePlanResult EmptyClonePlanResult = new(null, new EquatableArray<Diagnostic>([]));
}

internal sealed record CatalogModel
(
  string NamespaceName,
  EquatableArray<CatalogEntryModel> EntriesEquatableArray
);

internal sealed record ManifestModel
(
  string NamespaceName,
  string AssemblyName,
  EquatableArray<ManifestStateModel> StatesEquatableArray
);

internal sealed record ManifestStateModel
(
  string Type,
  string Name,
  string? Persistent,
  string CloneKind,
  EquatableArray<ManifestActionModel> ActionsEquatableArray
);

internal sealed record ManifestActionModel
(
  string Type,
  string Name,
  string? Method,
  EquatableArray<ManifestParameterModel> ParametersEquatableArray,
  string? Catalog,
  bool Tracked,
  string Origin = ManifestActionModel.SourceOrigin,
  string? Handler = null,
  string? Response = null
)
{
  public const string SourceOrigin = "source";

  public const string DeclaredOrigin = "declared";
}

internal sealed record ManifestParameterModel
(
  string Name,
  string Type,
  string? Default,
  bool Required
);

internal sealed record StateGraph
(
  EquatableArray<ActionSetMethodModel> DispatchMethodsEquatableArray,
  EquatableArray<ReducerHandlerModel> ReducerHandlersEquatableArray,
  EquatableArray<PersistenceModel> PersistenceLoadsEquatableArray,
  CatalogModel CatalogModel,
  ManifestModel? ManifestModel,
  ClonePlanResult ClonePlanResult,
  EquatableArray<GeneratorDiagnosticInfo> DiagnosticsEquatableArray
);
