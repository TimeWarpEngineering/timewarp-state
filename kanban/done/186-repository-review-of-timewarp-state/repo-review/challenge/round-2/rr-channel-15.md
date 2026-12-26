# RR-channel-15 by gpt-6.3-astra (reviewer-codex)

RR-channel-15 Revise

Opportunity. Remove the unused Wasm registration convenience method and assembly marker, and consolidate duplicated checks. Sample 04 (`program.cs:22-44`) and timewarp-architecture (`web-spa/program.cs:114-137`) resolve the endpoint separately to conditionally enable snapshots.

The environment fallback is an explicit resolver behavior (`timewarp-state-dev-tools-wasm.cs:103-111`). The project registration method is an intentional inner-loop switch exercised by `hosting-registration-tests.cs:213-245`. Exclude both from the unused-code claim.

Keep capture filtering in `span-ingest-mapping.cs:21-31`, remove the redundant server filter, and update tests that call `ShouldExport` directly. Resolve snapshot type information once before creating the initialization activity and pass it into serialization. Preserve the existing early return when metadata is missing.


Status: complete
