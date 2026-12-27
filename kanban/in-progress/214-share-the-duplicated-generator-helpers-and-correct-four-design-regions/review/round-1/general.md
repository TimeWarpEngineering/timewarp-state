# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 70d9f2977e871467612bb776c29baf5dd504f75c..32c861735f783319a2c94621a6cbfcf539cb8d7d
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the whole product diff against the task and the goal restatement, plus the code it reaches: the generator pipeline, graph builder, diagnostic conversion, the facts files linked into the analyzer project, and Mediator's request-pattern.type-names.cs.

RR-generator-06: ByMetadataName matches Mediator's current lookup. It tries the direct lookup first, then takes the single accessible candidate, and returns null when two are accessible. It is also used for IRequest<T>. The new test covers one visible plus one hidden interface, and two visible interfaces.

RR-generator-09: all four Design regions are corrected and no other rerun-limit text remains in source or tests. ClonePlanResult holds GeneratorDiagnosticInfo. The graph builder adds the clone diagnostics to the shared output and CloneEmitter no longer reports them, so each is reported once. StateGeneratorDiagnostics.Find knows TWSG002, a failure without a source location still maps to Location.None, and the message arguments keep their order. The new test checks that the plan is Unchanged and the location is on the replacement tree.

RR-generator-11: suffix removal, IsPartial and the state interface name live in StateSymbolFacts, and the partial header in ActionFactExtractor.PartialTypeHeaders. The static modifier is still emitted only for reducers, header order and hint names are unchanged, and each placement check keeps its own conditions. Dispatch names now agree with catalog names and with the analyzer's method name plus ActionSet lookup.

The recorded Results and validation steps cover the change and leave the full test files to CI. No findings.
