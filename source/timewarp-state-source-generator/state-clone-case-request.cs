#region Purpose
// One arm of a runtime-type switch the planner has not emitted yet.
#endregion

#region Design
// Depth is filled when the dispatch is materialized, from the named type's base-chain length. Guard limits a non-sealed BCL case to the exact runtime type.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed class CaseRequest
{
  public CaseRequest(ITypeSymbol typeSymbol, string variable, int depth, bool guard)
  {
    TypeSymbol = typeSymbol;
    Variable = variable;
    Depth = depth;
    Guard = guard;
  }

  public ITypeSymbol TypeSymbol { get; }
  public string Variable { get; }
  public int Depth { get; }
  public bool Guard { get; }
}

