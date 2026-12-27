## Goal (implementer restatement)

Close the gaps in the action rules
- **RR-generator-02:** Constructed: TWS0001 does not check an action that gets `IAction` through another interface.
- **RR-generator-05:** Constructed: TWS0002 does not look inside a `[Reducer]` `Reduce` method.
- **RR-generator-07:** A `[CatalogAction]` can be dropped with no diagnostic.
- **RR-generator-10:** Delete lookups for types that no longer exist, and an unused method.
- TWS0001 uses `AllInterfaces`.
- TWS0002 also looks inside a `[Reducer]` method.
- Report the reason when a `[CatalogAction]` is dropped. An existing test expects silence and changes.
- Delete the three lookups for types that no longer exist, and `GetParameters`.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

2026-12-27 — Implement task 212 in the claimed worktree.

Verified all four findings against the claimed source. The generator already knows the dispatch failure and whether a hand-written method binds. Reporting TWSG004 there keeps that decision in one place and allows a diagnostic even when no state fact exists. Chose Error to match TWS0014. The previous catalog skip test moved into the failure fixture to keep the original file under 500 lines.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:53:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1074ec85-97f3-4723-a1e9-e816baf47b99, max-turns 120, artifacts verdict.json — 2026-12-27T07:56:27Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:00:36Z

## Results

TWS0001 now checks inherited action interfaces once per concrete type. TWS0002 covers the exact Reduce overload selected for a [Reducer] action. TWSG004 reports why a requested catalog entry cannot be generated at the [CatalogAction] attribute. Removed three obsolete handler and action lookups and the unused GetParameters helper.

### How to validate

- Smoke by compiling a misplaced action implementing IBaseAction, a reducer that calls a state entry method, and a catalog action whose hand-written dispatch method has the wrong signature.
- Expect TWS0001 once per misplaced type, TWS0002 on the call in the selected overload only, and TWSG004 on the attribute naming the incompatible method.
- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 names and splitting the oversized test file for TWA0038.
- The four test files below are Fixie sources without a standalone JARIBU_MULTI guard. CI runs them as projects. Both projects also passed locally in sequence.
- `dotnet fixie timewarp-state-analyzer-tests -c Release --no-build` passed all 97 tests including `timewarp-state-action-analyser-tests.cs`.
- `handler-must-not-send-action-analyzer-tests.cs` passed in the same analyzer run.
- `dotnet fixie timewarp-state-source-generator-tests -c Release --no-build` passed all 192 tests including `action-catalog-failure-tests.cs`.
- `action-catalog-source-generator-tests.cs` passed in the same generator run.
- `ganda repo audit --fix` passed 45 checks with zero failures and four advisories covering build style, another active task, release permissions and written paths.

#### Round 1 fix pass

- Smoke by following the TWSG004 link from the action catalog rules and comparing the documented signature and message with the extractor and descriptor.
- Expect the page to distinguish placement errors from failed catalog generation and explain how to repair a handwritten method.
- `./bin/dev build` passed with zero warnings and errors. The C# diff contains only comments.
- `handler-must-not-send-action-analyzer-allow-tests.cs` (M4) is a Fixie source without a standalone `#if !JARIBU_MULTI` guard. CI runs it. No test files changed.
- `ganda repo audit --fix` passed 45 checks with zero failures and four advisories.

### Review disposition

- Round 1 (effort 2, roster: general): 0 bugs, 3 suggestions open (M1, M2, M3), 1 nit wontfix (M4, constructed trigger). M1 documents TWSG004 and its interaction with TWSG003. M2 corrects the TWS0001 and TWS0002 descriptions. M3 explains the explicit catalog request and diagnostic path in the generator design comments. Record: `review/round-1/`.
- Round 2 (effort 2, roster: general): 0 open. M1, M2 and M3 are fixed, M4 stays wontfix (nit, constructed trigger), and no new findings. Final counts: 3 suggestions fixed, 1 nit wontfix. Disposition: accepted-exceptions. Record: `review/round-2/`.

## Review

- Round 1 requested changes. Addressed M1, M2 and M3 in the fix pass. M4 remains wontfix as recorded by the reviewer.
- Round 2: Done
