# RR-clone-06 by gpt-6.3-astra (reviewer-codex)

RR-clone-06 Revise

**Corrected claim — Opportunity.** Share sealed reference types whose complete instance-field hierarchy is demonstrably immutable, whose field types are all shared, and whose members require no ignored-field handling.

`state-clone-planner.objects.cs:42-81` and `state-clone-planner.collections.cs:38-43,69-73` support the allocation and identity concerns. The dev-tools repository map consists of sealed records and immutable collections. `RepoExplorerTree.razor:282` dispatches filtering on input. `RepoExplorerJumpBox.razor:159` and `RepoExplorerPage.razor:138-151` depend on map identity. The additional copying is evident from the code. Its elapsed cost remains unmeasured.

Passing existing metadata checks does not establish complete field visibility. `state-clone-planner.metadata.cs:43-58,120-147,161-175` permits reference-assembly inspection that cannot prove the absence of private mutable fields. Require source visibility or verified implementation metadata throughout the hierarchy. Keep recursive or incompletely inspected types cloned. Preserve generated root methods as required by `roots.cs:178-183`.

The existing `Should_Clone_Reference_Assembly_Record` test uses an unsealed `Dto` and should remain unchanged. Add separate positive sharing and negative hidden-mutable-field tests.


Status: complete
