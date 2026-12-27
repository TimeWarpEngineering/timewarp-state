# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 49cd87881eafb2aa79df5ffa5ea359c7f3876e80..4060dedc526db1b7733ff71accbd873a2c64a549
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/topics/analyzers.md:208

Opportunity (documentation drift). The TWSG003 docs describe the rule this change deleted. analyzers.md:208 says that for a record or struct Action, or an ActionSet in a record or struct state, 'the method generator omits the method without TWSG003'. source/timewarp-state-analyzer/readme.md:22 says 'ActionSet methods: only for a plain class Action in a class state; other shapes do not trigger TWSG003'. Trigger (produced): a record Action in a non-partial state now gets a TWSG003 error, and the reader looks up that id. Impact: the diagnostic's own reference page says the error cannot happen. The bullet list at analyzers.md:210-216 also omits the new Load failures: a state member or LoadActionSet that conflicts with Load(CancellationToken?), and a missing LoadPersistentStateRequest when TimeWarp.State.Plus is not referenced. Fix: in both files, state that TWSG003 covers every recognized action set whatever its shape, and drop the 'Each case used to emit generated code' and pre-beta.17 wording. Add the two Load bullets to analyzers.md. Recurrence: judgment only; no existing check compares diagnostic docs with generator behavior.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-state-source-generator/generator-diagnostic-info.cs:12

Opportunity. Three Design regions no longer match the code. (1) generator-diagnostic-info.cs:12 says TWSG003 is an Error 'because every case it reports used to emit generated code that did not compile'. Record and struct shapes used to emit nothing, so the reason no longer holds. (2) The analyzer contract table in extractors/persistence-fact-extractor.cs:14-20 omits the two assumptions this task now guards: no conflicting Load member or action set, and LoadPersistentStateRequest being available. RR-generator-03 named that gap in the table as evidence. (3) tests/timewarp-state-source-generator-tests/golden-sources.cs:7-11 says the golden files were written by the four pre-142 generators and that every case keeps to shapes they served, but persistence-bare.verified.txt now pins empty output for an unbound attribute. Trigger (produced): the next agent reads these regions as intent. Impact: they state a false rationale and an incomplete contract. Fix: say TWSG003 is an Error because a requested member cannot be generated, add two TWSG003 rows to the table, and describe the bare case as the unbound-attribute case. Recurrence: judgment only; region prose is not machine-checked.

## Reviewer notes

Reviewed the whole diff against master, the full extractors, the persistence and dispatch emitters, the graph builder, the declared-action extractor, the changed tests and golden file, the task card, the source findings from task 186, and the recorded Results.

RR-generator-08: ServedBefore and the second syntax predicate are gone, and every non-null Analyze result with a Failure reaches TWSG003. The class versus record and struct distinction remains only to decide whether a hand-written near overload owns the method name. The card's 'keep generating class overloads with a different signature' allows that, and the reason is recorded in the Design region. FindSameSignature now also requires arity zero and by-value parameters, which matches C# overload rules.

RR-generator-03: ForAttributeWithMetadataName uses the attribute's real metadata name, and the request metadata name matches the type in Plus. The Load conflict check covers a state type named Load, non-method members, an identical hand-written signature, and a zero-parameter LoadActionSet that would generate dispatch. A LoadActionSet with parameters, or one that itself fails, does not block Load. Declared actions take an Action parameter, so they cannot collide.

Tests: the former silent cases now assert one TWSG003 with its reason. New persistence cases cover aliases, a lookalike attribute, distinct overloads, a missing Plus request, a hand-written Load, a Load property and Load dispatch, and the driver now checks that the output compiles. The emptied persistence-bare golden file is an intended contract change explained in Results, not a weakened check. The implementer's restatement matches the task, and the recorded validation covers the change.

Conclusion: no correctness bugs. One documentation drift finding (M1) and one stale Design region finding (M2) are open. No targeted command was needed, and no gates were run.
