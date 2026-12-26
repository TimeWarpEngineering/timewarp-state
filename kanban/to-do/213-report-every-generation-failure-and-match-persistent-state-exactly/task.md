# Report every generation failure, and match `[PersistentState]` exactly

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-generator-08:** Delete the rules kept only for code written before tasks 141 and 142.
- [ ] **RR-generator-03:** Constructed: `[PersistentState]` can emit a `Load` that does not compile, with no TWSG diagnostic.

## What to do

Report TWSG003 for each recognized action set, whatever its shape. Bind `[PersistentState]` by its full name. Report a `Load` that could not compile. Keep generating class overloads with a different signature.

## Findings

### RR-generator-08

- **Where:** `generator/extractors/action-set-shape.cs:13-19,29-37,59,84,91,101-102`; `generator/extractors/action-fact-extractor.cs:16-18,85`;
  `generator/extractors/persistence-fact-extractor.cs:7-9,25`
- **Final wording:** A generation failure is reported or silent depending on `ServedBefore`. Persistence discovery matches a short attribute name. Fix: Report TWSG003 for every recognized action set, and bind the attribute by its full name. Keep generating class overloads with a different signature.

### RR-generator-03

- **Where:** `generator/extractors/persistence-fact-extractor.cs:72-104`; `generator/emitters/persistence-emitter.cs:36,46`
- **Final wording:** Both shapes emit code that does not compile, and no TWSG diagnostic says why. Fix: check for the member and for the request type, and report TWSG003.
- **Fix:** check both in the extractor and report TWSG003. The first check looks at the state's members and at its action sets. The second is
  `GetTypeByMetadataName` for the request type.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T26 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
