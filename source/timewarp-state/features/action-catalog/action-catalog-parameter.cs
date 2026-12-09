#region Purpose
// Describes one parameter of a cataloged action (name, CLR type, required/default, JSON schema).
#endregion

#region Design
// Immutable sealed record filled by the generator from the action's first explicit constructor. JsonSchema is null
// for complex types, which are recorded only by ClrType.

// One parameter of a cataloged action, taken from the first explicit constructor of the action.
// Constructor parameter name.
// CLR type of the parameter.
// False when the constructor declares a default value.
// C# source text of the default value, or null when required.
// JSON schema for primitives, strings, Guid, DateTime and enums; null for complex types, which v1 records by
// ClrType only.
#endregion

namespace TimeWarp.State;

public sealed record ActionCatalogParameter
(
  string Name,
  Type ClrType,
  bool IsRequired,
  string? DefaultValue,
  string? JsonSchema
);
