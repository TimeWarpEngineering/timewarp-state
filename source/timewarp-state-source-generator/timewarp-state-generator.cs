#region Purpose
// The one TimeWarp.State incremental generator: extracts equatable facts, builds the State graph once, and runs the
// emitters for dispatch methods, the action catalog, persistence Load, clones and registration, and the State
// manifest.
#endregion

#region Design
// [Reducer] handlers (task 144, Option 3b) are one more emitter on the same graph. TimeWarp.Mediator dispatches to them
// through GeneratedHandlerAttribute; ReducerAnalyzer (TWS0014) reports a [Reducer] this emitter does not serve.
// Replaces the four pre-142 generators (ActionSet method, action catalog, persistence, clone). Each of those found
// its own inputs. Task 140 Option 1, decided by Steve 2026-11-06.
// Extraction reports TWSG004 directly, outside the graph and without a tracking name, because a failed
// catalog request may have no ActionFact to carry the diagnostic.
// Graph pipeline (steps named in TrackingNames, pinned by generator-incrementality-tests):
//   State.Actions       CreateSyntaxProvider: ActionFactExtractor. One ActionFact per *ActionSet.Action, including
//                       the [Reducer] handler (task 144) from the shared ReducerFacts rule.
//   State.Declared      CreateSyntaxProvider: DeclaredActionExtractor. ActionFacts (origin "declared") for the
//                       requests a Mediator GeneratedRequestPattern declares under a state (task 160). Another
//                       generator emits those Actions, so State cannot see them; it serves the declaration instead.
//   State.Persistence   CreateSyntaxProvider: PersistenceFactExtractor. One PersistenceFact per [PersistentState].
//   State.States        CreateSyntaxProvider: StateFactExtractor. One StateFact per concrete IState type.
//   State.Assembly      CompilationProvider.Select: assembly name and whether the manifest attribute exists.
//   State.ClonePlan     CompilationProvider.Select: the clone planner, a semantic stage that reruns on every
//                       compilation change. Its equatable result keeps the graph Cached when the plan is equal.
//   State.Graph         the facts collected and combined, then StateGraphBuilder.Build, once.
//   State.Emit.*        projections of the graph, one per emitter. Dispatch, Reducer and Persistence are SelectMany,
//                       so each method, handler or Load is compared and emitted on its own. Catalog, Manifest and Clone are one value
//                       each. Diagnostics are re-joined to the current compilation's trees when reported.
// ForAttributeWithMetadataName is not used. Task 141 measured that it does not defeat caching here. The catalog is
// now one more part of the action fact, so one transform analyzes each action once.
// Output is identical to the old generators for every existing shape (golden-parity-tests). The manifest is new.
// Analyzers stay in their own project and read the same per-symbol rules: facts/ is compiled into both projects as
// linked source. There is one graph builder.
#endregion

namespace TimeWarp.State.SourceGenerator;

[Generator]
public sealed class TimeWarpStateGenerator : IIncrementalGenerator
{
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<(ActionFact? Fact, GeneratorDiagnosticInfo? Diagnostic)> extractedIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (syntaxNode, _) => ActionFactExtractor.IsCandidateSyntax(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => ActionFactExtractor.Extract(generatorSyntaxContext, cancellationToken)
      );

    IncrementalValuesProvider<ActionFact> incrementalValuesProvider = extractedIncrementalValuesProvider
      .Where(static result => result.Fact is not null)
      .Select(static (result, _) => result.Fact!)
      .WithTrackingName(TrackingNames.Actions);

    IncrementalValuesProvider<ActionFact> declaredIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (syntaxNode, _) => DeclaredActionExtractor.IsCandidateSyntax(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => DeclaredActionExtractor.Extract(generatorSyntaxContext, cancellationToken)
      )
      .Where(static factEquatableArray => factEquatableArray is not null)
      .SelectMany(static (factEquatableArray, _) => factEquatableArray!.Value)
      .WithTrackingName(TrackingNames.Declared);

    IncrementalValuesProvider<PersistenceFact> persistenceIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (syntaxNode, _) => PersistenceFactExtractor.IsCandidateSyntax(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => PersistenceFactExtractor.Extract(generatorSyntaxContext, cancellationToken)
      )
      .Where(static persistenceFact => persistenceFact is not null)
      .Select(static (persistenceFact, _) => persistenceFact!)
      .WithTrackingName(TrackingNames.Persistence);

    IncrementalValuesProvider<StateFact> statesIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (syntaxNode, _) => StateFactExtractor.IsCandidateSyntax(syntaxNode),
        transform: static (generatorSyntaxContext, cancellationToken) => StateFactExtractor.Extract(generatorSyntaxContext, cancellationToken)
      )
      .Where(static stateFact => stateFact is not null)
      .Select(static (stateFact, _) => stateFact!)
      .WithTrackingName(TrackingNames.States);

    IncrementalValueProvider<AssemblyFact> incrementalValueProvider = context.CompilationProvider
      .Select(static (compilation, _) => new AssemblyFact
      (
        compilation.AssemblyName,
        compilation.GetTypeByMetadataName(ManifestEmitter.AttributeMetadataName) is not null
      ))
      .WithTrackingName(TrackingNames.Assembly);

    IncrementalValueProvider<ClonePlanResult> clonePlanIncrementalValueProvider = context.CompilationProvider
      .Select(static (compilation, cancellationToken) => CloneEmitter.Plan(compilation, cancellationToken))
      .WithTrackingName(TrackingNames.ClonePlan);

    IncrementalValueProvider<StateGraph> graphIncrementalValueProvider = incrementalValuesProvider.Collect()
      .Combine(declaredIncrementalValuesProvider.Collect())
      .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
      .Combine(persistenceIncrementalValuesProvider.Collect())
      .Combine(statesIncrementalValuesProvider.Collect())
      .Combine(incrementalValueProvider)
      .Combine(clonePlanIncrementalValueProvider)
      .Select(static (input, _) => StateGraphBuilder.Build
      (
        input.Left.Left.Left.Left,
        input.Left.Left.Left.Right,
        input.Left.Left.Right,
        input.Left.Right,
        input.Right
      ))
      .WithTrackingName(TrackingNames.Graph);

    IncrementalValuesProvider<ActionSetMethodModel> dispatchIncrementalValuesProvider = graphIncrementalValueProvider
      .SelectMany(static (stateGraph, _) => stateGraph.DispatchMethodsEquatableArray)
      .WithTrackingName(TrackingNames.EmitDispatch);

    IncrementalValuesProvider<ReducerHandlerModel> reducersIncrementalValuesProvider = graphIncrementalValueProvider
      .SelectMany(static (stateGraph, _) => stateGraph.ReducerHandlersEquatableArray)
      .WithTrackingName(TrackingNames.EmitReducer);

    IncrementalValuesProvider<PersistenceModel> loadsIncrementalValuesProvider = graphIncrementalValueProvider
      .SelectMany(static (stateGraph, _) => stateGraph.PersistenceLoadsEquatableArray)
      .WithTrackingName(TrackingNames.EmitPersistence);

    IncrementalValueProvider<CatalogModel> catalogIncrementalValueProvider = graphIncrementalValueProvider
      .Select(static (stateGraph, _) => stateGraph.CatalogModel)
      .WithTrackingName(TrackingNames.EmitCatalog);

    IncrementalValueProvider<ManifestModel?> manifestIncrementalValueProvider = graphIncrementalValueProvider
      .Select(static (stateGraph, _) => stateGraph.ManifestModel)
      .WithTrackingName(TrackingNames.EmitManifest);

    IncrementalValueProvider<ClonePlanResult> cloneIncrementalValueProvider = graphIncrementalValueProvider
      .Select(static (stateGraph, _) => stateGraph.ClonePlanResult)
      .WithTrackingName(TrackingNames.EmitClone);

    IncrementalValuesProvider<GeneratorDiagnosticInfo> diagnosticsIncrementalValuesProvider = graphIncrementalValueProvider
      .SelectMany(static (stateGraph, _) => stateGraph.DiagnosticsEquatableArray)
      .WithTrackingName(TrackingNames.EmitDiagnostics);

    context.RegisterSourceOutput(dispatchIncrementalValuesProvider, static (sourceProductionContext, actionSetMethodModel) => DispatchMethodEmitter.Emit(actionSetMethodModel, sourceProductionContext));
    context.RegisterSourceOutput(reducersIncrementalValuesProvider, static (sourceProductionContext, reducerHandlerModel) => ReducerHandlerEmitter.Emit(reducerHandlerModel, sourceProductionContext));
    context.RegisterSourceOutput(loadsIncrementalValuesProvider, static (sourceProductionContext, persistenceModel) => PersistenceEmitter.Emit(persistenceModel, sourceProductionContext));
    context.RegisterSourceOutput(catalogIncrementalValueProvider, static (sourceProductionContext, catalogModel) => CatalogEmitter.Emit(catalogModel, sourceProductionContext));
    context.RegisterSourceOutput(manifestIncrementalValueProvider, static (sourceProductionContext, manifestModel) => ManifestEmitter.Emit(manifestModel, sourceProductionContext));
    context.RegisterSourceOutput(cloneIncrementalValueProvider, static (sourceProductionContext, clonePlanResult) => CloneEmitter.Emit(clonePlanResult, sourceProductionContext));
    context.RegisterSourceOutput
    (
      extractedIncrementalValuesProvider.Where(static result => result.Diagnostic is not null)
        .Select(static (result, _) => result.Diagnostic!)
        .Combine(context.CompilationProvider),
      static (sourceProductionContext, pair) => sourceProductionContext.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right))
    );
    context.RegisterSourceOutput
    (
      diagnosticsIncrementalValuesProvider.Combine(context.CompilationProvider),
      static (sourceProductionContext, pair) => sourceProductionContext.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right))
    );
  }
}
