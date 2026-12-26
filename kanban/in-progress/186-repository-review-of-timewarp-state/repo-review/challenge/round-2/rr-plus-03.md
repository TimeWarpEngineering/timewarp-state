# RR-plus-03 by gpt-6.3-astra (reviewer-codex)

RR-plus-03 Uphold

`route-state.cs:22–34` exposes three public constructors. The generated registration in `state-clone-planner.emit.cs:291` permits resolution without the reconciler. Architecture includes Plus in `web-spa/program.cs:181–195` and omits `AddTimeWarpStateRouting()`. Consequently, the subscription in `route-stack-location-reconciler.cs:37` never occurs. Sample 03 registers routing correctly.

The remedy must make both the sender-only and parameterless JSON constructors non-public, leaving the reconciler constructor as the sole public choice. Update direct-construction tests and verify JSON deserialization. The finding appropriately limits the demonstrated user impact.


Status: complete
