# RR-generator-11 by grok-4.7 (reviewer-grok)

RR-generator-11 Revise
The nesting checks are similar and some helpers are copied, but they are not one placement rule, and one shared `ActionPlacement` used by all three would change which shapes each path accepts.

`ActionSetShape.Analyze` (`action-set-shape.cs:75-83`) accepts a class or struct named `Action`, nested in a class whose name ends in `ActionSet`, nested in an `IState`. The method name is `Name.Replace("ActionSet", "")`, so every occurrence goes. `ResetActionSetCacheActionSet` becomes `ResetCache`.

`CatalogActionFacts.TryGetPlacement` (`catalog-action-facts.cs:39-52`) never reads `IState`. It rejects a type whose name is exactly `ActionSet`, rejects generics, and requires assembly visibility. `GetDefaultName` (`catalog-action-facts.cs:73-79`) drops only the suffix, and that string is the catalog name. `ReducerFacts.Analyze` (`reducer-facts.cs:78-86`) requires a class `Action` and `IState`. Its Design says it shares `ActionSetShape`'s nesting and then adds its own checks. `DeclaredActionFacts.TryPlace` (`declared-action-facts.cs:157-182`) is a fourth check, on a dotted name, and `DeclaredAction.MethodName` (`declared-action-facts.cs:77`) also drops only the suffix, so the same example stays `ResetActionSetCache`. No type in this repo uses an embedded `ActionSet`.

`IsPartial` is the same predicate in `ActionSetShape` (`action-set-shape.cs:221-225`) and `ReducerFacts` (`reducer-facts.cs:195-199`). `ReducerFacts` is linked into the analyzer, so it cannot call the generator type. `StateInterfaceMetadataName` is the same constant in `state-symbol-facts.cs:25` and `action-set-shape.cs:64`. The header and hint walk is three loops: `action-fact-extractor.cs:105-111` starts at the action set and adds `static`; `action-fact-extractor.cs:132-138` and `declared-action-extractor.cs:125-131` are the same state-method walk.

`CatalogActionFacts` and `ReducerFacts` are already the single owner for their analyzer and generator pair. A change inside one of those files does not make that pair disagree.

Corrected claim: Opportunity. Share the suffix strip, `IsPartial`, and the `IState` metadata name from `facts/`. Share the partial-header walk, with a start type and a static prefix for the reducer handler. Leave each placement check's extra constraints on that check.


Status: complete
