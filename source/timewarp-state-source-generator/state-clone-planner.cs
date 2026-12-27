#region Purpose
// Plans per-type clone methods for the clone stage of TimeWarpStateGenerator (CloneEmitter).
#endregion

#region Design
// The planner is partial so each concern lives in its own file. This file owns the compilation, the slot table,
// and Plan. Type names are resolved once per compilation in StateCloneTypeCatalog. Subtype lists are cached per
// target definition. Generated clone text stays the same as the single-file planner.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{
  private static readonly SymbolDisplayFormat FormatSymbolDisplayFormat = SymbolDisplayFormat.FullyQualifiedFormat;
  private const string UnsafeAccessor = "global::System.Runtime.CompilerServices.UnsafeAccessor";
  private const string UnsafeAccessorKind = "global::System.Runtime.CompilerServices.UnsafeAccessorKind";
  private const string GenericList = "global::System.Collections.Generic.List";
  private const string GenericDictionary = "global::System.Collections.Generic.Dictionary";

  private readonly Compilation Compilation;
  private readonly StateCloneTypeCatalog CatalogStateCloneTypeCatalog;
  private readonly Dictionary<ITypeSymbol, Slot> Slots = new(SymbolEqualityComparer.Default);
  private readonly Dictionary<INamedTypeSymbol, Holder> Holders = new(SymbolEqualityComparer.Default);
  private readonly Dictionary<INamedTypeSymbol, string?> MetadataProblems = new(SymbolEqualityComparer.Default);
  private readonly HashSet<string> UsedNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> GenericCloneNames = new(StringComparer.Ordinal);
  private readonly List<INamedTypeSymbol> SourceTypes = [];
  private readonly Dictionary<IAssemblySymbol, List<INamedTypeSymbol>> AssemblyTypes = new(SymbolEqualityComparer.Default);
  private readonly List<Slot> Roots = [];
  private readonly List<INamedTypeSymbol> ICloneableStates = [];
  private readonly HashSet<INamedTypeSymbol> ICloneableStateSet = new(SymbolEqualityComparer.Default);
  private readonly List<INamedTypeSymbol> OpenGenericICloneableStates = [];
  private readonly Dictionary<INamedTypeSymbol, (List<INamedTypeSymbol> Implementations, List<INamedTypeSymbol> Derived)> ClosedSubtypeCache =
    new(SymbolEqualityComparer.Default);
  private readonly Dictionary<IAssemblySymbol, List<IAssemblySymbol>> AssembliesReferencing = new(SymbolEqualityComparer.Default);
  private readonly INamedTypeSymbol? NamedTypeSymbol;
  private Compilation? FullCompilation;
  private CancellationToken PlanningCancellationCancellationToken;
  private int? JsonIgnoreAlways;
  private bool JsonIgnoreAlwaysResolved;

  public StateClonePlanner(Compilation compilation)
  {
    Compilation = compilation;
    CatalogStateCloneTypeCatalog = new StateCloneTypeCatalog(compilation);
    NamedTypeSymbol = CatalogStateCloneTypeCatalog.NamedTypeSymbol;
  }

  internal string? Plan(List<GeneratorDiagnosticInfo> diagnostics, CancellationToken cancellationToken)
  {
    PlanningCancellationCancellationToken = cancellationToken;
    PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
    if (NamedTypeSymbol is null)
    {
      return null;
    }

    CollectTypes(Compilation.Assembly.GlobalNamespace, SourceTypes);
    foreach (INamedTypeSymbol namedTypeSymbol in SourceTypes)
    {
      PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
      Consider(namedTypeSymbol);
    }

    CollectClosedGenerateCloneTypes();
    CollectClosedICloneableStates();
    PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
    PropagateErrors();
    Report(diagnostics);
    PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
    MaterializeDispatches();
    foreach (Slot rootSlot in Roots)
    {
      if (rootSlot.KindSlotKind == SlotKind.Share)
      {
        rootSlot.KindSlotKind = SlotKind.Clone;
        rootSlot.Statements = ["return source;"];
      }
    }

    return Emit();
  }
}
