# RR-core-07 by grok-4.7 (reviewer-grok)

RR-core-07 Uphold
Event 202 is declared as `JsonRequestHandledEventId` with the name `JsonRequestReceived`, the same name as event 201. Event 705 is `TimeWarpStateComponent_ShouldRenderEventId` with the name `TimeWarpStateComponent_Disposing`, the same name as event 707 (`event-ids.cs` 37–38, 67–69). Those are the only duplicated names in the list. The numeric ids differ, and `EventId` equality uses the id, so an id filter still separates them. The name string does not: `JsonRequestHandler.Handle` logs 202 at Debug (`json-request-handler.cs` 116) on every accepted JavaScript dispatch, and `ShouldRender` logs 705 at Trace (`timewarp-state-component.cs` 129–131). A filter or display keyed by name mixes 202 with 201 and 705 with 707. The Design sentence promises stable filtering by `EventId`, which the ids still satisfy; the defect is the copied names, not a broken id. Deriving the name from the field, or correcting the two strings, fixes it, and a uniqueness check would stop a repeat.
ORACLE_RESULT: Done

Status: complete
