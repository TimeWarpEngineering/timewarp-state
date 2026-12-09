#region Purpose
// Carries one field or auto-property the object cloner writes.
#endregion

#region Design
// FieldName is the metadata name, including the compiler backing-field spelling, so the accessor key stays stable.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal readonly struct CloneMember
{
  public CloneMember(ITypeSymbol typeSymbol, ITypeSymbol definitionTypeTypeSymbol, string fieldName, INamedTypeSymbol namedTypeSymbol, Location? location)
  {
    TypeSymbol = typeSymbol;
    DefinitionTypeTypeSymbol = definitionTypeTypeSymbol;
    FieldName = fieldName;
    NamedTypeSymbol = namedTypeSymbol;
    Location = location;
  }

  public ITypeSymbol TypeSymbol { get; }
  public ITypeSymbol DefinitionTypeTypeSymbol { get; }
  public string FieldName { get; }
  public INamedTypeSymbol NamedTypeSymbol { get; }
  public Location? Location { get; }
}

