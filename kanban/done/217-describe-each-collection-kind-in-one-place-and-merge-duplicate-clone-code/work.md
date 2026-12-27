## Goal (implementer restatement)

Describe each collection kind in one place, and merge duplicate clone code.

- RR-clone-07. One table row per collection kind, with required members.
- Include its metadata name, whether it is a dictionary, whether it is immutable, how its comparer is read, how it is created, and how an item is added.
- Derive the case lists and the predicates from the table.
- RR-clone-08. Delete duplicated and redundant planner code.
- Merge the two construction emitters, and keep the fallback to the constructor accessor.
- Remove the redundant dispatch depth and two name checks.
- Keep the Design sentences on output equality and history.
- The golden file must not change.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Verified the catalog, collection cases, construction paths and dispatch filters against the review findings in the claimed task 217 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T10:03:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 7f85831a-4271-4c6d-aa45-a56cba54e026, max-turns 120, artifacts verdict.json — 2026-12-27T10:05:25Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T10:08:05Z

## Results

The clone planner uses one row per BCL collection type to drive recognition, dispatch order, sharing, comparer arguments, construction and insertion. Both constructor paths use the same emitter and preserve the ordinary constructor accessor fallback. Dispatch depth is computed during sorting and the planner checks ICloneable state names once. Generated golden files are unchanged.

### How to validate

Smoke — Build and run the clone generator and runtime fixtures in CI. Compare the generated clone text with `golden/clone.verified.txt` with golden updates disabled.

Expect — Identical source and diagnostics, preserved comparer and stack order, one clone per cyclic collection, and compilable required-member and private constructor cases.

- `./bin/dev build` passed with zero warnings and errors after correcting identifier and comment diagnostics.
- `./bin/dev --capabilities` lists no files parameter for test. The files below have no `#if !JARIBU_MULTI` guard. CI runs their Fixie suites.
- Supplemental smoke via `TIMEWARP_STATE_UPDATE_GOLDEN=0 dotnet run --file /tmp/state217-smoke.fzxFff.cs` passed 55 invocations against the Release assemblies. The temporary harness included the test dependencies in the Roslyn reference set after the initial incomplete reference set failed the counter golden comparison.
- `golden-parity-tests.cs` passed all six checks including Given_Clone.
- `state-clone-shape-collections-tests.cs` passed all four inputs.
- `state-clone-shape-constructors-tests.cs` passed all seven inputs.
- `state-clone-correctness-tests.cs` passed seven nameability and two comparer checks.
- `state-clone-correctness-record-tests.cs` awaits CI.
- `state-clone-shape-metadata-tests.cs` awaits CI.
- `generated-clone-collections-tests.cs` passed collection and polymorphic dispatch checks.
- `generated-clone-constructors-tests.cs` passed constructor checks.
- `generated-clone-edge-tests.cs` passed cycle, copy constructor and wrapped comparer checks.
- `generated-clone-generics-tests.cs` passed generic and tuple checks.
- `generated-clone-sharing-tests.cs` passed sharing checks.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings reported.

### Round 1 fixes

M1 removed the redundant constructor branch. A parameterless constructor still wins regardless of accessibility. Otherwise the planner prefers accessible constructors and then the fewest parameters. M2 moved the depth explanation to the emitter that orders dispatch cases.

- `./bin/dev build` passed with zero warnings and errors.
- `TIMEWARP_STATE_UPDATE_GOLDEN=0 dotnet run --file /tmp/state217-fix.BDm6Ds.cs` invoked the Release tests directly. The temporary harness emitted nullable and reflection warnings. All four files lack a standalone Jaribu guard and run through Fixie in CI.
- `golden-parity-tests.cs` passed all six checks including Given_Clone with no golden changes.
- `state-clone-shape-constructors-tests.cs` passed all seven inputs.
- `state-clone-correctness-record-tests.cs` passed both checks.
- `state-clone-shape-metadata-tests.cs` passed all eleven cases.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings.

### Review

- Round 1, effort 2, roster general, at commit a141e0f2. No behavior change found. Zero bugs, one suggestion open (M1) and one nit open (M2).
- Round 2, effort 1, roster general, at commit a2673a9f. Reviewed the round 1 fix delta. M1 and M2 are fixed, with no new findings.
- Final counts: zero open, two fixed (one suggestion, one nit), zero wontfix.
- Disposition: clean. The framework is `review/review-framework.md`. Findings are in `review/round-1/merged.md` and `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
