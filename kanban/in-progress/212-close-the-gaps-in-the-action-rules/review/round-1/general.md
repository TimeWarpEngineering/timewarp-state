# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7bd76dc98a7523a1593974d81ac21702036a8253..3af3adc8ec6e0fd5f5c24f3fd8bc8d35ee3c455f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-state-analyzer/readme.md:22

Opportunity (documentation drift). The new build-breaking error TWSG004 is in no user documentation; git grep finds it only in the generator source and tests. Trigger (produced): any reader who looks up the id after a build fails, since every other TWSG rule is listed. Impact: builds that passed with a silently dropped [CatalogAction] now fail with an undocumented id. Fix: add a TWSG004 row after TWSG003 in source/timewarp-state-analyzer/readme.md; add a TWSG004 section, and a mention in the intro paragraph, in documentation/topics/analyzers.md; add a row to the rules table in documentation/topics/action-catalog.md. In the TWSG003 section of analyzers.md, qualify 'the generator emits nothing and reports nothing, so a build that passed still passes' and 'An *ActionSet whose parent does not implement IState is ignored without a diagnostic': both are now false when the Action has [CatalogAction]. The TWSG003 row in the analyzer readme ('other shapes are skipped silently') needs the same qualifier. Recurrence: a proposed test that every descriptor id in the analyzer and generator assemblies appears in analyzers.md.

### M2 — Severity: suggestion — Status: open

- Location: documentation/topics/analyzers.md:30

Opportunity (documentation drift). Two pages still describe what this change removed. (a) documentation/topics/analyzers.md:30 says TWS0002 covers the legacy TimeWarp.State.ActionHandler<> and 'still looks that name up' for IActionHandler<>. Both lookups are deleted, and the page does not say that the selected [Reducer] Reduce method is now covered. The same paragraph was corrected in the analyzer readme only. (b) source/timewarp-state-analyzer/timewarp-state-action-analyzer.cs.md, under 'Implementation Details' and 'Key Methods', describes syntax node registrations and the methods AnalyzeTypeDeclaration, ImplementsIAction and IsNestedInIState, none of which exist now. Trigger (produced): the text at this commit. Impact: readers are told about lookups and methods that are gone and not told about the new reducer coverage. Fix: carry the new readme wording into analyzers.md:30; in the .cs.md, delete the 'Key Methods' section and replace the registration list with one sentence on the AllInterfaces symbol action. Recurrence: keep the rule scope text in one place and link to it.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-state-source-generator/extractors/action-set-shape.cs:16

Opportunity. Design regions, which count as intent evidence, now contradict the code. action-set-shape.cs:16-24 says a Failure on a shape not served before 'is skipped silently, because an Error would break a build that passes today', that the catalog generator 'skips the entry on any Failure', and that an uncallable user method makes the catalog 'skip the entry (M3)' because such code compiled. TWSG004 deliberately reverses that for any Action with [CatalogAction]. Trigger (produced): the text at this commit. Impact: a later reader following the stated intent would remove TWSG004 or lower its severity. Fix: say in action-set-shape.cs that the method generator stays silent for those shapes, but an explicit [CatalogAction] that cannot be served is TWSG004 (task 212). In generator-diagnostic-info.cs, state why TWSG004 is an Error (the attribute is an explicit request, matching TWS0014) and restore the missing comma before TWSG003 in the Purpose line. In timewarp-state-generator.cs, note in the pipeline Design that TWSG004 is reported straight from the extraction step, outside the graph and with no tracking name, because no ActionFact may exist; the region currently says every step is named in TrackingNames. Recurrence: judgment only, no check proposed.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-analyzer/handler-must-not-send-action-analyzer.cs:119

Violation, constructed. [AllowActionSend] on a [Reducer] action set class suppresses TWS0002 with no TWS0003. HasAllowActionSend walks the type that contains Reduce, which is the action set, so the class-level attribute exempts the call. AnalyzeNamedType reports TWS0003 only when IsHandlerType is true, and an action set is not a handler type. Found by reading the code; no command was run. Trigger (constructed): someone puts [AllowActionSend] on an action set class whose Reduce dispatches an action; a search of this repo's tests and samples shows AllowActionSend only in the analyzer tests, on handlers, and the card says the org reducers found only assign fields. Impact: breaks the rule in allow-action-send-attribute.cs that TWS0003 still fires so an exemption cannot silently rot. The method-level attribute on Reduce is handled by AnalyzeMethod, though no test covers it. Fix: for a reducer body, honour only the attribute on the method, or have AnalyzeNamedType also report on an action set that owns a selected Reduce. Recurrence: a case in handler-must-not-send-action-analyzer-allow-tests.cs. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full source and test diff against the card and the implementer restatement, with the surrounding code: ActionSetShape, CatalogActionFacts, ReducerFacts, the extractor and generator pipeline, DeclaredActionExtractor, the diagnostic model, the AllowActionSend attribute and its tests, and the user documentation.

TWS0001: AllInterfaces covers interfaces inherited through other interfaces and base types. The symbol action reports once per partial type, and record structs are now covered as well. Abstract types and interfaces stay excluded.

TWS0002: IsReducerBody filters by name and parameter count, then uses ReducerFacts.Analyze and IsReducer, so only the selected overload counts. The generated Handler does not invalidate the plan, because ReducerFacts ignores members this generator emitted. Removing the legacy lookups matches the card.

TWSG004: the reasons cover a missing state, a non-class ActionSet, an uncallable hand-written method and every ActionSetShape failure. Placement failures return early and are reported by TWS0004, so I found no silent drop left for a source [CatalogAction]. The diagnostic travels beside the fact rather than inside it, so the State.Actions step still compares only facts. A non-partial state with a plain class Action gets both TWSG003 and TWSG004, on different locations and for different missing outputs, which I accept.

Tests: the old silent-skip test moved to the new fixture, kept its no-entry and compile assertions, and gained the diagnostic assertion the card calls for, so no check was weakened. The recorded results cover the change.

Conclusion: the code is sound. The open findings are documentation and Design region drift (M1, M2, M3). M4 is a constructed exemption gap, recorded as wontfix.
