# RR-generator-02 by grok-4.7 (reviewer-grok)

RR-generator-02 Uphold
Constructed, and the mechanism holds. `ImplementsIAction` at `timewarp-state-action-analyzer.cs:80-81` reads `Interfaces` and then only walks `BaseType`. `Interfaces` is the directly named set, so `class Action : IBaseAction` where `IBaseAction : IAction` (`i-base-action.cs:7`) is not an `IAction` to this rule and returns before the nesting check. Web-spa has on the order of 150 such action classes and 3 that name `IAction`. `IInternalAction : IAction` (`i-internal-action.cs:18`) is the same hole. No action of that shape was found outside a state, so the failing input is constructed. The base-class walk does not close it: a base that itself only names `IBaseAction` is also missed. `SyntaxKind.RecordStructDeclaration` is a separate kind on `RecordDeclarationSyntax` and is not registered at lines 47-49. Line 56 reads `abstract` off the part being visited, so one partial part can be reported for a type that is abstract on another part. Comparing `ToString()` with `"TimeWarp.Mediator.IAction"` is what the direct case happens to match. A symbol action on the merged type, `IsAbstract`, `AllInterfaces` containing the `IAction` symbol, and a containing type that implements `IState` removes those gaps. Interfaces are `IsAbstract`, so the interface itself is not reported.


Status: complete
