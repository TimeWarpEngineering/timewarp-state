## Goal (implementer restatement)

- Read CommitDate as UTC in the assembly extensions
- Parse with `CultureInfo.InvariantCulture` and `DateTimeStyles.AdjustToUniversal`
- A test covers one value with `Z` and one without. Both give the same UTC time
- Say in `work.md` which release carries the change. The timewarp-build-tasks change waits for that release
- The change is safe on its own: a value without a zone reads the same as today. This task does not cut a release.

## Session

- Implementation on 2026-12-27. Checked timewarp-build-tasks review 030 T3 and RR-package-04. The writer still emits UTC seconds without a suffix and the reader still uses the default TryParse overload.
- TimeWarp.State.Plus 12.0.0-beta.27 is the planned release. Wait for its publication before adding Z in timewarp-build-tasks T5.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:02:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 313eebb6-f84e-4ead-9f80-f02dd493489f, max-turns 80, artifacts verdict.json — 2026-12-26T21:04:31Z

## Results

AssemblyInfo.CommitDate now reads both suffix-free and Z-suffixed build timestamps as UTC using the invariant culture. AssumeUniversal preserves the clock time of older values and gives them UTC kind. AdjustToUniversal keeps the version dialog from converting Z timestamps to local time. The planned package is TimeWarp.State.Plus 12.0.0-beta.27.

### How to validate

- Smoke — Read CommitDate from assemblies with metadata values `2026-12-23T23:45:12` and `2026-12-23T23:45:12Z` in a non-UTC time zone.
- Expect — Both return 23:45:12 on December 23, 2026 with DateTimeKind.Utc.
- `./bin/dev build` passed with zero warnings and errors after correcting TWA0053 and TWA0023.
- `tests/timewarp-state-plus-tests/extensions/assembly-extensions-tests.cs` compiled. This Fixie project test has no `#if !JARIBU_MULTI` guard and `./bin/dev test` has no files parameter. CI runs both inputs.
- `ganda repo audit --fix` passed 46 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths). Updated the tw-amuru reference in BannedSymbols.txt.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed commit d92da8d77a34e534fb886b2069ea4ad5c04bcf65.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`. Files: `review/review-framework.md` and `review/round-1/`.
- The restated goal matches the task. No misread.
- The record above said the new test compiled but not that it passed. The reviewer ran the already built test assembly with `TZ=Asia/Bangkok` and `dotnet vstest … --TestCaseFilter:"FullyQualifiedName~CommitDate_Should_"` to check that the faked assembly metadata reaches `CommitDate`. Both inputs passed. The adapter ignored the filter, so the whole Plus test project ran: 56 passed, 1 skipped (the `SkipExample` sample).

## Review

- Round 1: Done
