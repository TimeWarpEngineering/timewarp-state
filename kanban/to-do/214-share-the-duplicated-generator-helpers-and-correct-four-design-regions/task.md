# Share the duplicated generator helpers and correct four Design regions

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 212
- 213

## Checklist

- [ ] **RR-generator-06:** State's copy of Mediator's request-pattern reader has fallen behind.
- [ ] **RR-generator-09:** Design regions record a rerun limit that Roslyn does not have.
- [ ] **RR-generator-11:** One owner for the action-set placement rule and for the partial type header.

## What to do

- One helper each for removing the `ActionSet` suffix, `IsPartial`, the state interface name and the partial type header. Each placement check keeps its own limits.
- Use Mediator's request reader and delete the copy. If Mediator does not expose it, port its accessible-candidate lookup.
- Correct the four Design regions about reruns, and carry clone diagnostics as plain data.

## Findings

### RR-generator-06

- **Where:** `generator/facts/declared-action-facts.cs`; `generator/facts/declared-action-facts.templates.cs:149-166`; `Directory.Packages.props:13`
- **Final wording:** State's copy of Mediator's reader lacks the fallback for a name that an inaccessible type duplicates. The response can be missing from the manifest. Handler names are not affected. Fix: Port the accessible-candidate lookup, or use Mediator's reader and delete the copy.

### RR-generator-09

- **Where:** `generator/extractors/action-fact-extractor.cs:26-27`; `generator/facts/reducer-facts.cs:28-29`;
  `generator/extractors/declared-action-extractor.cs:31-32`; `tests/timewarp-state-source-generator-tests/generator-incrementality-tests.cs:9`;
  `generator/graph/state-graph.cs:2-3,13-14`
- **Final wording:** Roslyn 5.12.0 reruns the transform for unchanged trees, so four Design regions are wrong. The fix also stores plain diagnostic data in the graph instead of `Diagnostic`.
- **Fix:** correct the four regions. Carry clone diagnostics as `GeneratorDiagnosticInfo`, like the other facts, which makes the Purpose true.

### RR-generator-11

- **Where:** `generator/extractors/action-set-shape.cs:64,76-83,221`; `generator/facts/reducer-facts.cs:195`;
  `generator/facts/catalog-action-facts.cs:76-78`; `generator/facts/declared-action-facts.cs:77`; `generator/facts/state-symbol-facts.cs:25`;
  `generator/extractors/action-fact-extractor.cs:105-111,132-144`; `generator/extractors/declared-action-extractor.cs:125-145`
- **Final wording:** The three placement checks accept different shapes on purpose, so one shared rule would be wrong. Only helpers are duplicated, and one removes every `ActionSet` in a name instead of the suffix. Fix: Share the suffix removal, `IsPartial`, the state interface name and the partial header. Leave each check's own limits.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T27 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
