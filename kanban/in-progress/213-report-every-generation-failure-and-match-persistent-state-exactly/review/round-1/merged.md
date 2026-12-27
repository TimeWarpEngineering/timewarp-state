# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 49cd87881eafb2aa79df5ffa5ea359c7f3876e80..4060dedc526db1b7733ff71accbd873a2c64a549
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/topics/analyzers.md:208

Opportunity (documentation drift). The TWSG003 docs describe the rule this change deleted. analyzers.md:208 says that for a record or struct Action, or an ActionSet in a record or struct state, 'the method generator omits the method without TWSG003'. source/timewarp-state-analyzer/readme.md:22 says 'ActionSet methods: only for a plain class Action in a class state; other shapes do not trigger TWSG003'. Trigger (produced): a record Action in a non-partial state now gets a TWSG003 error, and the reader looks up that id. Impact: the diagnostic's own reference page says the error cannot happen. The bullet list at analyzers.md:210-216 also omits the new Load failures: a state member or LoadActionSet that conflicts with Load(CancellationToken?), and a missing LoadPersistentStateRequest when TimeWarp.State.Plus is not referenced. Fix: in both files, state that TWSG003 covers every recognized action set whatever its shape, and drop the 'Each case used to emit generated code' and pre-beta.17 wording. Add the two Load bullets to analyzers.md. Recurrence: judgment only; no existing check compares diagnostic docs with generator behavior.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state-source-generator/generator-diagnostic-info.cs:12

Opportunity. Three Design regions no longer match the code. (1) generator-diagnostic-info.cs:12 says TWSG003 is an Error 'because every case it reports used to emit generated code that did not compile'. Record and struct shapes used to emit nothing, so the reason no longer holds. (2) The analyzer contract table in extractors/persistence-fact-extractor.cs:14-20 omits the two assumptions this task now guards: no conflicting Load member or action set, and LoadPersistentStateRequest being available. RR-generator-03 named that gap in the table as evidence. (3) tests/timewarp-state-source-generator-tests/golden-sources.cs:7-11 says the golden files were written by the four pre-142 generators and that every case keeps to shapes they served, but persistence-bare.verified.txt now pins empty output for an unbound attribute. Trigger (produced): the next agent reads these regions as intent. Impact: they state a false rationale and an incomplete contract. Fix: say TWSG003 is an Error because a requested member cannot be generated, add two TWSG003 rows to the table, and describe the bare case as the unbound-attribute case. Recurrence: judgment only; region prose is not machine-checked.

## Reviewer summary

Round 1 review of task 213 at 4060dedc. The generator change does what the card asks, and I found no correctness bugs. Every recognized action set that fails dispatch generation now reports TWSG003. [PersistentState] binds by its full metadata name, aliases included. A Load that would collide with an existing member or action set, or that lacks the Plus request type, is reported and not emitted. Class overloads with a different signature still generate.

Two findings are open for a fix pass. M1: the TWSG003 text in documentation/topics/analyzers.md and source/timewarp-state-analyzer/readme.md still says record and struct shapes do not trigger TWSG003, which is now false, and it omits the new Load failures. M2: three source Design regions are out of date.

The implementer's restated goal matches the task, so there is no misread to record. I ran no build, tests or audit. I relied on the recorded results: build clean, 199 tests passed, audit with zero failures and four warnings. I added a short Review note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
