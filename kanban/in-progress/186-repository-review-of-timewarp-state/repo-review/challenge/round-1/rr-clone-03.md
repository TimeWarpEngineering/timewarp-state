# RR-clone-03 by grok-4.7 (reviewer-grok)

RR-clone-03 Uphold

`FindMetadataProblem` sends every `[ReferenceAssembly]` type to `ReferenceAssemblyProblem` and does not call `FullView` (`metadata.cs:51-54`, `161-168`). That check returns null when every visible instance property is an auto-property and every ordinary method is compiler-generated (`metadata.cs:120-152`). A referenced assembly is imported with the default public metadata surface, and the trigger has no `InternalsVisibleTo`, so an internal field or auto-property is absent from `GetMembers`. `EnumerateFields` and `EnumerateAutoProperties` therefore never assign it, and the clone keeps the value set by construction (`objects.cs:83-141`). The same acceptance happens for a private field when no visible property or method looks suspicious. The repo already records that a reference assembly drops private class fields (`state-clone-generator-test-driver.cs` design) and that a computed property on such a type is rejected (`Given_Reference_Assembly_Type_With_Computed_Property`). The reviewer's open question about the reference-assembly emitter is not required: this branch never inspects non-public members. A public auto-property's own backing field is still copied by the `<Name>k__BackingField` name, and a visible method or non-auto property already produces TWSG002. The remedy is a real choice: reading the implementation assembly preserves today's plain DTOs, while failing every non-record class from a non-framework reference assembly also fails those DTOs.


Status: complete
