# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4060dedc526db1b7733ff71accbd873a2c64a549..0ae3d4c3d3a060a36a0e711a2885acaa0c0749ef
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/topics/analyzers.md:208

Opportunity (documentation drift). The TWSG003 docs said record and struct shapes do not trigger the diagnostic, and they omitted the new Load failures. Fixed in b0177a49: analyzers.md and source/timewarp-state-analyzer/readme.md now say TWSG003 covers every recognized action set whatever the Action or state shape. The outdated 'used to emit' and pre-beta.17 wording is gone. analyzers.md lists the Load conflict and the missing LoadPersistentStateRequest, with the instruction to reference TimeWarp.State.Plus. The text matches ActionSetShape.Analyze, ActionFactExtractor.GetMethod and PersistenceFactExtractor.Extract.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-state-source-generator/generator-diagnostic-info.cs:12

Opportunity. Three Design regions no longer matched the code. Fixed in b0177a49: generator-diagnostic-info.cs now says TWSG003 is an Error because the generator cannot produce a requested state member. The contract table in persistence-fact-extractor.cs has rows for the Load conflict and for LoadPersistentStateRequest. golden-sources.cs describes persistence-bare as the unbound-attribute case that emits no source or diagnostics.

## Reviewer notes

Reviewed the fix delta 4060dedc..0ae3d4c3. Outside the task kitchen it changes two documentation files and the comment regions of three C# files. No executable code changed.

Checked each new statement against the current code. Every non-null Analyze result with a Failure reaches TWSG003 for class, record and struct shapes. A hand-written method owns the name for record and struct shapes, while a plain class Action in a class state still gets an overload with a different signature, as analyzers.md now says. HasLoadConflict and the GetTypeByMetadataName check match the two new documentation bullets and the two new contract table rows. persistence-bare is the only bare golden case, so the golden-sources.cs wording is accurate.

Searched the tree outside kanban for leftover wording about the deleted rule. The remaining beta.17 mentions are release history. The recorded Results cover the fix pass.

Conclusion: M1 and M2 are fixed, with no new findings. No targeted command was needed and no gates were run.
