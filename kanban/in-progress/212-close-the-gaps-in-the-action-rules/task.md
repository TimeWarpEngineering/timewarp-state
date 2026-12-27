# Close the gaps in the action rules

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 192

## Checklist

- [ ] **RR-generator-02:** Constructed: TWS0001 does not check an action that gets `IAction` through another interface.
- [ ] **RR-generator-05:** Constructed: TWS0002 does not look inside a `[Reducer]` `Reduce` method.
- [ ] **RR-generator-07:** A `[CatalogAction]` can be dropped with no diagnostic.
- [ ] **RR-generator-10:** Delete lookups for types that no longer exist, and an unused method.

## What to do

- TWS0001 uses `AllInterfaces`.
- TWS0002 also looks inside a `[Reducer]` method.
- Report the reason when a `[CatalogAction]` is dropped. An existing test expects silence and changes.
- Delete the three lookups for types that no longer exist, and `GetParameters`.

## Findings

### RR-generator-02

- **Where:** `analyzer/timewarp-state-action-analyzer.cs:47-49,56,73-82`
- **Final wording:** The rule reads only directly named interfaces, so `IAction` through `IBaseAction` is missed. No misplaced action was found. Fix: a symbol action that uses `AllInterfaces`.
- **Fix:** one symbol action on named types: not abstract, `AllInterfaces` contains the `IAction` symbol, and some containing type implements `IState`.
  This removes the three registrations and the text comparison.

### RR-generator-05

- **Where:** `analyzer/handler-must-not-send-action-analyzer.cs:178-180,285-299`
- **Final wording:** TWS0002 looks only inside handler types, and a `[Reducer]` method is outside one. The org reducers found only assign fields.
- **Fix:** treat the method that `ReducerFacts` selects as a handler body. The analyzer project already compiles that file.

### RR-generator-07

- **Where:** `generator/extractors/action-fact-extractor.cs:85,158-164`; `analyzer/catalog-action-analyzer.cs:7`
- **Final wording:** A correctly placed attribute is dropped, and an existing test asserts the silence. Fix: report the reason on the attribute, as TWS0014 does.
- **Fix:** return a reason, as `ReducerFacts` does for TWS0014, and report it on the attribute.

### RR-generator-10

- **Where:** `analyzer/handler-must-not-send-action-analyzer.cs:31,33,35`; `generator/extractors/action-set-constructor-parser.cs:89-90`
- **Final wording:** The three type names exist in neither State nor Mediator beta.13, and `GetParameters` has no caller.
- **Fix:** delete them, with the matching text in the file's Design region and in `analyzer/readme.md:42`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T25 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
