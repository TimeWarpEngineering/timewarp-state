## Session

Task 216 implementation in the claimed worktree, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:25:49Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 12823e85-473b-4a37-b36e-480c087a60ea, max-turns 80, artifacts verdict.json — 2026-12-27T09:29:16Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:31:04Z

## Goal (implementer restatement)

- Share immutable objects instead of copying them on every action.
- RR-clone-06 — Share types that cannot change instead of copying them on every action.
- Share a sealed type only when every instance field in its hierarchy is visible, read-only and shareable.
- Keep recursive types cloned.
- A reference assembly is not proof. A clean metadata check is not proof.
- Test one shared type and one with a hidden mutable field.
- Measure first. The filter box in `timewarp-dev-tools` copies its whole repository map on every keystroke.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.
- M1. Explain when sealed classes and records keep their identity and when they still clone.
- M2. Give Clock a mutable member so the runtime test depends on [field: CloneShared].

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Before editing the planner I checked ClassifyObject and ClassifyCollection. Only value types could take the ordinary object sharing path. Immutable collections already use the element, key and value slots.

The current timewarp-dev-tools RepoExplorerState already marks RepositoryExplorerResult with [CloneShared]. I measured the cost of the unannotated case separately. A temporary Release net11.0 consumer used the Repo Explorer RepositoryMap record definitions with stand-in enums, ten projects, one slice per project, 100 types per slice and one declaration per type. Each mutable holder was cloned 100 times to warm up and 1,000 times under Stopwatch and GC.GetAllocatedBytesForCurrentThread. The unannotated holder went from a distinct map at 861.92 µs and 375,345 bytes per clone to the same map at 0.49 µs and 264 bytes. The annotated control kept identity and allocated 264 bytes in both runs. These single runs measure generated cloning only. They do not establish a change in end-to-end keystroke latency.

## Results

Generated clones now reuse sealed objects when the full hierarchy is available in source and every instance field is readonly and shareable. Immutable collections reuse those elements, even when a leaf also declares its own Clone method. Recursive links, mutable base fields, instance events, members with explicit clone policies and metadata-only hierarchies retain the existing clone path.

### How to validate

Smoke the two Fixie groups below from their respective Release net11.0 output directories. Neither file has a standalone Jaribu guard. CI runs both as part of the suite. Expect the immutable list and record to retain identity, the inherited counters to change independently, the cycle to point into the clone and a reference record with a hidden field to retain its generated field copy.

- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 on the recursive test property.
- `generated-clone-sharing-tests.cs` — `FIXIE_TESTS_PATTERN='GeneratedCloneShapeTests.Should_.*' dotnet timewarp-state-tests.dll` passed.
- `state-clone-shape-metadata-tests.cs` — `FIXIE_TESTS_PATTERN='StateCloneSourceGenerator_.Should_Check_Metadata_Types.*' dotnet timewarp-state-source-generator-tests.dll` passed all 11 cases.
- `ganda repo audit --fix` passed with 45 checks, zero failures and four warnings.

#### Round 1 fixes

M1 documents the source and field requirements for automatic sharing and when to use explicit sharing. M2 makes the clock mutable so automatic sharing cannot mask a missing field attribute.

Smoke the following Fixie group in `tests/timewarp-state-tests/bin/Release/net11.0`. Expect the annotated clock to retain identity and the ignored clock to be absent. These files have no standalone Jaribu guard and also run in CI.

- `./bin/dev build` passed with zero warnings and errors.
- `generated-clone-shape-fixtures.cs` — compiled with the test assembly and exercised by the constructor tests.
- `generated-clone-constructors-tests.cs` — `FIXIE_TESTS_PATTERN='GeneratedCloneShapeTests.Should_.*' dotnet timewarp-state-tests.dll` passed all 29 cases in the group, including the field-targeted attribute test.
- `generated-clone-sharing-tests.cs` — the same run passed the immutable, hidden state and recursive link assertions.
- `ganda repo audit --fix` passed with 46 checks, zero failures and three warnings (build code style, pull request OIDC and unmatched paths).

### Review disposition

Outcome: accepted-exceptions after two rounds, effort 1, `general` reviewer only. No finding is open.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 (M1) | 0 |
| nit | 0 | 1 (M2) | 1 (M3) |

M3 is accepted because its trigger is constructed: a state that also implements a type on the always-shared list, such as `IComparer`. Round 1 searched the org's master checkouts for one and found none.

The review files are `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
