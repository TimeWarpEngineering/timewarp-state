# Keep the question mark on nullable parameters of generated action methods

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-generator-01:** A generated dispatch method loses the `?` on reference-type parameters.

## What to do

Add the nullable annotation to the signature text in `action-set-constructor-parser.cs:142,190`. Leave the `typeof` text alone.

**Done when:** a caller can pass `null` to a `string?` parameter without a warning.

## Findings

### RR-generator-01

- **Where:** `generator/extractors/action-set-constructor-parser.cs:142,190`; `generator/emitters/dispatch-method-emitter.cs:53`
- **Final wording:** The signature text omits the nullable annotation (`action-set-constructor-parser.cs:142,190`), and warnings are errors in org repos. Fix: add the annotation to the signature type only, not to the `typeof` text.
- **Fix:** use `FullyQualifiedFormat` plus `IncludeNullableReferenceTypeModifier` for the parameter type at both lines. Keep the current format for the
  `typeof` name at line 145, because `typeof(string?)` does not compile.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T3 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
