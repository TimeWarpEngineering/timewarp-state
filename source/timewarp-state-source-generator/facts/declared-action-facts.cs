#region Purpose
// Reads TimeWarp.Mediator's GeneratedRequestPatternAttribute (and attributes derived from it) and turns each declared
// request that lives under a State type into a declared action: the state, the action set, and the expanded request,
// handler and request-interface names. Shared as linked source by the State generator (dispatch method, catalog entry,
// manifest row) and DeclaredActionAnalyzer (TWS0015).
#endregion

#region Design
// Roslyn generators cannot see each other's output. Another generator may emit State.XActionSet.Action and its
// handler; Mediator task 043 (15.0.0-beta.10) lets a source type declare those requests by constant name templates
// expanded once per contract type. This file is State's copy of that expansion. Mediator ships its reader inside its
// analyzer assembly, which State cannot reference, so the rules are mirrored here and pinned by
// DeclaredActionFactsTests against Mediator's documented set:
// - Templates come from a constructor parameter named requestTypeName / handlerTypeName / requestInterfaceName (a
//   default value is enough) or from a const string field RequestTypeName / HandlerTypeName / RequestInterfaceName
//   on the attribute class chain. Contracts come from a constructor parameter named contracts. Properties are not
//   read: a getter body does not survive in a reference assembly.
// - Placeholders: {Host} (the attributed type's dotted full name), {Contract} (the contract's simple name),
//   {ContractType} (the contract's dotted full name). Anything else, an unmatched brace, a generic host or contract,
//   or a name that is not a dotted type name makes that pattern (or contract) expand to nothing here.
// Failures are silent on purpose. Mediator's TWM013 already reports a pattern it cannot read or expand, and two
// diagnostics for one typo help nobody. State only adds TWS0015 for its own fact: a declared action the final
// compilation does not contain.
// Placement (State's own rule, the same shape a source action must have): the request is
// <container>.<Name>ActionSet.Action, where <Name> is not empty and <container> resolves to a non-generic type in
// this assembly that implements TimeWarp.State.IState. Any other declared request is Mediator's business only.
// Templates and name resolution: declared-action-facts.templates.cs.

// True when attributeClass is the pattern attribute or derives from it.
// Mediator stops at the first template that does not expand; so does State.
// State's placement rule: <container>.<Name>ActionSet.Action with a non-generic State container
// declared in this assembly.
#endregion

namespace TimeWarp.State.Facts;

internal sealed class DeclaredAction
{
  public DeclaredAction
  (
    INamedTypeSymbol namedTypeSymbol,
    INamedTypeSymbol contractNamedTypeSymbol,
    INamedTypeSymbol stateNamedTypeSymbol,
    string actionSetName,
    string requestName,
    string handlerName,
    string requestInterfaceName,
    AttributeData attributeData
  )
  {
    NamedTypeSymbol = namedTypeSymbol;
    ContractNamedTypeSymbol = contractNamedTypeSymbol;
    StateNamedTypeSymbol = stateNamedTypeSymbol;
    ActionSetName = actionSetName;
    RequestName = requestName;
    HandlerName = handlerName;
    RequestInterfaceName = requestInterfaceName;
    AttributeAttributeData = attributeData;
  }

  public INamedTypeSymbol NamedTypeSymbol { get; }

  public INamedTypeSymbol ContractNamedTypeSymbol { get; }

  public INamedTypeSymbol StateNamedTypeSymbol { get; }

  public string ActionSetName { get; }

  public string RequestName { get; }

  public string HandlerName { get; }

  public string RequestInterfaceName { get; }

  public AttributeData AttributeAttributeData { get; }

  public string MethodName => ActionSetName.Substring(0, ActionSetName.Length - "ActionSet".Length);
}

internal static partial class DeclaredActionFacts
{
  public const string PatternAttributeMetadataName = "TimeWarp.Mediator.GeneratedRequestPatternAttribute";

  public static INamedTypeSymbol? GetPatternAttribute(Compilation compilation) =>
    compilation.GetTypeByMetadataName(PatternAttributeMetadataName);

  public static bool IsPattern(INamedTypeSymbol? namedTypeSymbol, INamedTypeSymbol patternAttributeNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, patternAttributeNamedTypeSymbol)) return true;
    }

    return false;
  }

  public static List<DeclaredAction> Read
  (
    INamedTypeSymbol namedTypeSymbol,
    Compilation compilation,
    INamedTypeSymbol patternAttributeNamedTypeSymbol,
    CancellationToken cancellationToken
  )
  {
    List<DeclaredAction> actions = [];
    INamedTypeSymbol? stateInterfaceNamedTypeSymbol = compilation.GetTypeByMetadataName(StateSymbolFacts.StateInterfaceMetadataName);
    if (stateInterfaceNamedTypeSymbol is null) return actions;

    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (!IsPattern(attributeData.AttributeClass, patternAttributeNamedTypeSymbol)) continue;

      ReadOne(namedTypeSymbol, compilation, stateInterfaceNamedTypeSymbol, attributeData, actions);
    }

    return actions;
  }

  private static void ReadOne
  (
    INamedTypeSymbol namedTypeSymbol,
    Compilation compilation,
    INamedTypeSymbol stateInterfaceNamedTypeSymbol,
    AttributeData attributeData,
    List<DeclaredAction> actions
  )
  {
    if (!TryReadTemplate(attributeData, "requestTypeName", "RequestTypeName", out string requestTemplate)) return;
    if (!TryReadTemplate(attributeData, "handlerTypeName", "HandlerTypeName", out string handlerTemplate)) return;
    if (!TryReadTemplate(attributeData, "requestInterfaceName", "RequestInterfaceName", out string interfaceTemplate)) return;
    if (!TryReadContracts(attributeData, out ImmutableArray<TypedConstant> contracts)) return;

    string? hostName = DottedName(namedTypeSymbol);
    foreach (TypedConstant typedConstant in contracts)
    {
      if (typedConstant.Value is not INamedTypeSymbol contractNamedTypeSymbol || contractNamedTypeSymbol.TypeKind == TypeKind.Error) continue;
      if (DottedName(contractNamedTypeSymbol) is not { } contractName) continue;

      if (!TryExpand(requestTemplate, hostName, contractNamedTypeSymbol.Name, contractName, out string requestName)
          || !TryExpand(handlerTemplate, hostName, contractNamedTypeSymbol.Name, contractName, out string handlerName)
          || !TryExpand(interfaceTemplate, hostName, contractNamedTypeSymbol.Name, contractName, out string interfaceName))
        return;

      if (!IsDottedTypeName(requestName) || !IsDottedTypeName(handlerName)) continue;

      requestName = StripGlobal(requestName);
      if (!TryPlace(compilation, stateInterfaceNamedTypeSymbol, requestName, out INamedTypeSymbol stateNamedTypeSymbol, out string actionSetName)) continue;

      actions.Add
      (
        new DeclaredAction(namedTypeSymbol, contractNamedTypeSymbol, stateNamedTypeSymbol, actionSetName, requestName, StripGlobal(handlerName), StripGlobal(interfaceName), attributeData)
      );
    }
  }

  public static bool TryPlace
  (
    Compilation compilation,
    INamedTypeSymbol namedTypeSymbol,
    string requestName,
    out INamedTypeSymbol stateNamedTypeSymbol,
    out string actionSetName
  )
  {
    stateNamedTypeSymbol = null!;
    actionSetName = string.Empty;
    string[] segments = requestName.Split('.');
    if (segments.Length < 3 || segments[segments.Length - 1] != "Action") return false;

    string actionSet = segments[segments.Length - 2];
    if (!actionSet.EndsWith("ActionSet", StringComparison.Ordinal) || actionSet.Length == "ActionSet".Length) return false;

    string containerName = string.Join(".", segments, 0, segments.Length - 2);
    if (ResolveDotted(compilation, containerName) is not { } containerNamedTypeSymbol) return false;
    if (!SymbolEqualityComparer.Default.Equals(containerNamedTypeSymbol.ContainingAssembly, compilation.Assembly)) return false;
    if (containerNamedTypeSymbol.IsGenericType) return false;
    if (!StateSymbolFacts.ImplementsState(containerNamedTypeSymbol, namedTypeSymbol)) return false;

    stateNamedTypeSymbol = containerNamedTypeSymbol;
    actionSetName = actionSet;
    return true;
  }
}
