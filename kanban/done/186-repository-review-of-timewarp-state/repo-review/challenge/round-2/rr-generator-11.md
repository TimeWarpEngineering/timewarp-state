# RR-generator-11 by gpt-6.3-astra (reviewer-codex)

RR-generator-11 Revise

`ActionSetShape.Analyze` accepts class or struct actions within an `IState`. `CatalogActionFacts.TryGetPlacement` at lines 39–52 checks visibility and genericity without requiring `IState`. `ReducerFacts.Analyze` at lines 78–86 requires a class action and an `IState`. A single acceptance predicate would change those contracts.

The naming discrepancy is real. `ResetActionSetCacheActionSet` becomes `ResetCache` through `Replace` in `action-set-shape.cs:83`, while suffix removal preserves `ResetActionSetCache`. No matching embedded-name example was found in State. The partial-header walks and `IsPartial` predicates are duplicated. The analyzer project already links the shared facts files at lines 21–25.

**Corrected claim:** Opportunity. Centralize suffix removal, `IsPartial`, the state interface metadata name, and the header and hint-path construction. Parameterize the header walk for reducer static declarations. Preserve each consumer’s placement constraints. Test embedded suffixes and the distinct accepted shapes.


Status: complete
