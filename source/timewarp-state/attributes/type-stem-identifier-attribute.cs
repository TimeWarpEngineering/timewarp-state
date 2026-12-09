#region Purpose
// Marks a name that keeps its short form under TWA0023, with the reason it may not end with its type stem.
#endregion

#region Design
// TimeWarp.SourceGenerators matches the TWA0023 opt-out by the simple name TypeStemIdentifierAttribute,
// so this internal copy works without a reference to TimeWarp.Architecture.Attributes. Each assembly
// that opts out declares its own internal copy, so no public type is added to the package surface.
// TimeWarp.State.Blazor uses this copy through InternalsVisibleTo, so it does not declare its own.
// The reason is required, so each kept name says why it stays.
#endregion

namespace TimeWarp.State;

[AttributeUsage(AttributeTargets.All, Inherited = false, AllowMultiple = false)]
internal sealed class TypeStemIdentifierAttribute
(
  string reason
) : Attribute
{
  public string Reason { get; } = reason;
}
