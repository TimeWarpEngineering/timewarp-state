#region Purpose
// Equatable diagnostic data for TimeWarpStateGenerator, plus its descriptors: TWSG001 (nested [PersistentState]),
// TWSG002 (a clone cannot be generated), TWSG003 (a member cannot be generated), and TWSG004 (a catalog entry cannot be generated).
#endregion

#region Design
// A cached model must not hold a Location: it pins a SyntaxTree and compares by reference. LocationInfo keeps the
// file path, span and line span instead. Only failure results carry one, so a success model is not invalidated by
// an edit above it in the same file. ToLocation re-joins the real tree from the current compilation, so #pragma and
// .editorconfig severities apply (the Ramani and Mediator pattern). When the tree is gone it falls back to an
// external location with the same span.
// TWSG003 is an Error because the generator cannot produce a requested state member.
// TWSG004 is an Error because [CatalogAction] explicitly requests an entry, just as [Reducer] requests a
// handler under TWS0014. Silently omitting it would leave the catalog incomplete.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed record LocationInfo
(
  string FilePath,
  TextSpan TextSpan,
  LinePositionSpan LinePositionSpan
)
{
  public static LocationInfo? From(Location? location)
  {
    if (location is null || !location.IsInSource) return null;
    FileLinePositionSpan fileLinePositionSpan = location.GetLineSpan();
    return new LocationInfo(location.SourceTree?.FilePath ?? fileLinePositionSpan.Path ?? string.Empty, location.SourceSpan, fileLinePositionSpan.Span);
  }

  public Location ToLocation(Compilation? compilation)
  {
    if (compilation is not null)
    {
      foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
      {
        if (syntaxTree.FilePath == FilePath && TextSpan.End <= syntaxTree.Length)
          return Location.Create(syntaxTree, TextSpan);
      }
    }

    return Location.Create(FilePath, TextSpan, LinePositionSpan);
  }
}

internal sealed record GeneratorDiagnosticInfo
(
  string Id,
  LocationInfo? LocationInfo,
  EquatableArray<string> ArgumentsEquatableArray
)
{
  public Diagnostic ToDiagnostic(Compilation? compilation)
  {
    DiagnosticDescriptor diagnosticDescriptor = StateGeneratorDiagnostics.Find(Id);
    Location location = LocationInfo?.ToLocation(compilation) ?? Microsoft.CodeAnalysis.Location.None;
    return Diagnostic.Create(diagnosticDescriptor, location, ArgumentsEquatableArray.Cast<object>().ToArray());
  }
}

internal static class StateGeneratorDiagnostics
{
  public const string NestedPersistentStateId = "TWSG001";
  public const string CloneUnsupportedId = "TWSG002";
  public const string CannotGenerateMemberId = "TWSG003";

  public const string CannotCatalogActionId = "TWSG004";

  public static readonly DiagnosticDescriptor CannotCatalogActionDiagnosticDescriptor =
    new
    (
      CannotCatalogActionId,
      title: "Action cannot be cataloged",
      messageFormat: "[CatalogAction] on '{0}' cannot produce a catalog entry because {1}",
      category: "Generation",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true
    );

  public static readonly DiagnosticDescriptor NestedPersistentStateDiagnosticDescriptor =
    new
    (
      NestedPersistentStateId,
      title: "[PersistentState] is not supported on nested classes",
      messageFormat: "[PersistentState] is not supported on nested class '{0}'. Move the state to a top-level type.",
      category: "Persistence",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Policies nest actions in states, not states in other types. Nested [PersistentState] would emit a top-level partial that does not merge with the nested type."
    );

  public static readonly DiagnosticDescriptor CloneUnsupportedDiagnosticDescriptor =
    new
    (
      CloneUnsupportedId,
      title: "State clone cannot be generated",
      messageFormat: "Cannot generate a clone for '{0}'{2} because {1}. Implement ICloneable on '{0}', mark the member [CloneShared] to copy it by reference, or change the unsupported member.",
      category: "Cloning",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "The state clone source generator could not emit a clone. Implement ICloneable, mark the member [CloneShared] to copy it by reference, or change the member named in the message."
    );

  public static readonly DiagnosticDescriptor CannotGenerateMemberDiagnosticDescriptor =
    new
    (
      CannotGenerateMemberId,
      title: "State member cannot be generated",
      messageFormat: "Cannot generate '{0}' for '{1}' because {2}",
      category: "Generation",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "A TimeWarp.State generator found an input it cannot turn into code that compiles. It reports this instead of emitting broken code. Change the declaration named in the message."
    );

  public static DiagnosticDescriptor Find(string id) => id switch
  {
    CloneUnsupportedId => CloneUnsupportedDiagnosticDescriptor,
    CannotCatalogActionId => CannotCatalogActionDiagnosticDescriptor,
    CannotGenerateMemberId => CannotGenerateMemberDiagnosticDescriptor,
    NestedPersistentStateId => NestedPersistentStateDiagnosticDescriptor,
    _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown generator diagnostic id.")
  };
}
