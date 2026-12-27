# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 3af3adc8ec6e0fd5f5c24f3fd8bc8d35ee3c455f..5ce02f8a6da054d6b85d70daed22060d12b44113
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-analyzer/readme.md:23

Opportunity (documentation drift). The new error TWSG004 was in no user documentation, and the TWSG003 text said unsupported shapes are always silent. Fixed: the analyzer readme has a TWSG004 row and a qualified TWSG003 row; analyzers.md has an intro mention, a TWSG004 section and qualified TWSG003 text; action-catalog.md has a linked rule row. The severity, category, message and repair advice match the descriptor and IsCallableByCatalog.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/topics/analyzers.md:30

Opportunity (documentation drift). Two pages described lookups and methods this change removed. Fixed: analyzers.md now says TWS0002 checks only the selected Reduce overload of a [Reducer] action and every method of handlers derived from the two remaining base types; the IActionHandler<> and legacy ActionHandler<> text is gone. timewarp-state-action-analyzer.cs.md now describes the single AllInterfaces symbol action, and the Key Methods section is deleted. Both match the analyzer source.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-state-source-generator/extractors/action-set-shape.cs:16

Opportunity. Design regions contradicted TWSG004. Fixed: action-set-shape.cs says the method generator omits the method silently for shapes not served before, while a correctly placed [CatalogAction] that cannot be served gets TWSG004, including when a hand-written method cannot bind. generator-diagnostic-info.cs states why TWSG004 is an Error and has the missing comma. timewarp-state-generator.cs states that extraction reports TWSG004 outside the graph and without a tracking name.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-state-analyzer/handler-must-not-send-action-analyzer.cs:119

Violation, constructed. [AllowActionSend] on a [Reducer] action set class suppresses TWS0002 with no TWS0003, because AnalyzeNamedType reports only for handler types and an action set is not one. Trigger (constructed): someone puts [AllowActionSend] on an action set class whose Reduce dispatches an action; round 1 found no such use in this repo. Impact: the exemption is not kept visible by TWS0003. Fix: for a reducer body, honour only the attribute on the method, or have AnalyzeNamedType also report on an action set that owns a selected Reduce. Recurrence: a case in handler-must-not-send-action-analyzer-allow-tests.cs. Rationale for wontfix: constructed trigger, recorded once; does not block. The fix pass did not change this code.

## Reviewer notes

Reviewed the delta from 3af3adc8 to 5ce02f8a: three documentation files, the TWS0001 analyzer page, and the comment changes in three generator files. A filtered diff showed that no C# line outside comments changed, so the round 1 conclusions on behaviour still hold.

I checked each new statement against the code. The TWSG004 message, category and severity match the descriptor. The advice for a hand-written method (accessible instance method, returns Task, action parameters with their defaults, trailing CancellationToken? externalCancellationToken) matches FindSameSignature and IsCallableByCatalog. The statement that TWSG004 follows the TWS0004 placement check matches GetCatalogEntry. The statement that a set whose parent lacks IState still triggers TWSG004 matches the null analysis branch. The TWS0002 scope text matches the two remaining handler base types and the ReducerFacts selection. The TWS0001 sentence matches the symbol action. The pipeline note matches how the generator splits the fact from the diagnostic.

The new link to the TWSG004 section uses the same anchor form as the existing TWS0009 link, and the heading text matches it.

The work.md record covers the fix pass: build clean, audit with zero failures, no test files changed. The restatement still matches the task.

Conclusion: M1, M2 and M3 are fixed, M4 stays wontfix, and there are no new findings.
