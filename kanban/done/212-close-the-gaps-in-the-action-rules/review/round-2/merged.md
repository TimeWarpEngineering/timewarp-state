# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 3af3adc8ec6e0fd5f5c24f3fd8bc8d35ee3c455f..5ce02f8a6da054d6b85d70daed22060d12b44113
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-analyzer/readme.md:23

Opportunity (documentation drift). The new error TWSG004 was in no user documentation, and the TWSG003 text said unsupported shapes are always silent. Fixed: the analyzer readme has a TWSG004 row and a qualified TWSG003 row; analyzers.md has an intro mention, a TWSG004 section and qualified TWSG003 text; action-catalog.md has a linked rule row. The severity, category, message and repair advice match the descriptor and IsCallableByCatalog.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/topics/analyzers.md:30

Opportunity (documentation drift). Two pages described lookups and methods this change removed. Fixed: analyzers.md now says TWS0002 checks only the selected Reduce overload of a [Reducer] action and every method of handlers derived from the two remaining base types; the IActionHandler<> and legacy ActionHandler<> text is gone. timewarp-state-action-analyzer.cs.md now describes the single AllInterfaces symbol action, and the Key Methods section is deleted. Both match the analyzer source.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-state-source-generator/extractors/action-set-shape.cs:16

Opportunity. Design regions contradicted TWSG004. Fixed: action-set-shape.cs says the method generator omits the method silently for shapes not served before, while a correctly placed [CatalogAction] that cannot be served gets TWSG004, including when a hand-written method cannot bind. generator-diagnostic-info.cs states why TWSG004 is an Error and has the missing comma. timewarp-state-generator.cs states that extraction reports TWSG004 outside the graph and without a tracking name.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-state-analyzer/handler-must-not-send-action-analyzer.cs:119

Violation, constructed. [AllowActionSend] on a [Reducer] action set class suppresses TWS0002 with no TWS0003, because AnalyzeNamedType reports only for handler types and an action set is not one. Trigger (constructed): someone puts [AllowActionSend] on an action set class whose Reduce dispatches an action; round 1 found no such use in this repo. Impact: the exemption is not kept visible by TWS0003. Fix: for a reducer body, honour only the attribute on the method, or have AnalyzeNamedType also report on an action set that owns a selected Reduce. Recurrence: a case in handler-must-not-send-action-analyzer-allow-tests.cs. Rationale for wontfix: constructed trigger, recorded once; does not block. The fix pass did not change this code.

## Reviewer summary

Round 2 review of task 212 at 5ce02f8a, covering the fix pass since round 1. No findings are open. M1, M2 and M3 are fixed, and I found nothing new.

M1: TWSG004 is now documented in the analyzer readme, analyzers.md and action-catalog.md, and the TWSG003 text no longer says these cases are always silent. M2: analyzers.md now describes the selected [Reducer] overload and drops the deleted lookups, and the TWS0001 page describes the single symbol action. M3: the Design regions now say an explicit [CatalogAction] that cannot be served is TWSG004, why it is an error, and why it is reported outside the graph. M4 stays wontfix because its trigger is constructed, so the disposition is accepted-exceptions.

I compared the new text with the extractor, the descriptor and both analyzers. The C# changes in the fix pass are comments only.

I ran no build, tests or audit. I relied on the recorded results: 97 analyzer tests and 192 generator tests passed in the implement pass, and the build and audit were clean again after the fix pass. The implementer restatement matches the task, so there is no misread to record. I added the round 2 disposition under Results in work.md and left it unstaged.

Risk to know about: TWSG004 is an error, so a project whose [CatalogAction] was silently dropped will now fail to build. This is intended and now documented.
