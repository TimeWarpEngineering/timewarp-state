# RR-generator-05 by grok-4.7 (reviewer-grok)

RR-generator-05 Uphold
Constructed. `AnalyzeInvocation` returns unless the containing type is a handler (`handler-must-not-send-action-analyzer.cs:178-180`). `IsHandlerType` (`:285-299`) is only `StateActionHandler<>`, the legacy handler bases, or `IActionHandler<>`. A `[Reducer]` `Reduce` is a static method on the action set. `ReducerHandlerEmitter` generates a handler whose body is only `ActionSet.Reduce(...)`. `static void Reduce` is not async, so `state.OtherAction()` or `state.Sender.Send(...)` is not CS4014 and is not TWS0002. `Given_SenderSend_OfIBaseAction` shows the same send is reported when it sits in a handler. The org reducers that are present only assign fields. `ReducerFacts.IsReducer` is private and `Analyze` does not return the method, so the analyzer has to match that shape or `ReducerFacts` has to expose it. The analyzer project already compiles `reducer-facts.cs`. Calls hidden in a helper that `Reduce` calls stay invisible, which is the same limit the rule already has for handlers.

ORACLE_RESULT: Done

Status: complete
