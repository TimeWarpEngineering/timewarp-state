## Session

- Rechecked local CI tool resolution on 2026-12-27.

- Fix pass 2 investigated the local CI E2E failure on 2026-12-27.

- Implementation: 01a2b55b-78d4-7d22-a08f-3cde052a1526 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:53:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 77adfc0b-ff9d-4e09-a22a-35b1894ea769, max-turns 120, artifacts verdict.json — 2026-12-27T02:57:00Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T03:17:13Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T03:30:06Z

## Goal (implementer restatement)

Check every state class, including those with an intermediate base

- **RR-generator-04:** Constructed: TWS0009 accepts a state the store cannot create.
- **RR-generator-12:** TWS0010 and TWS0011 skip states that derive from an intermediate base.
- **RR-generator-13:** Documentation drift for TWS0001 and TWS0009.
- **RR-plus-12:** Constructed: the injectable-constructor policy accepts constructors that the container cannot call.
- TWS0009 requires a public constructor on every concrete state, and rejects parameter types that the container cannot supply, such as `Guid` or an enum.
- TWS0010 and TWS0011 walk the whole base chain, so states with an intermediate base are checked.
- Correct the TWS0009 text in the same change, and correct or delete the TWS0001 page.
- These rules can report new errors in org repos. Build `timewarp-architecture` and Copic against a local package before releasing.
- **Fix:** require a public constructor on every concrete state, at any depth of inheritance, with no `ICloneable` exception. Rewrite the message and Purpose around creation.
- **Fix:** a symbol action that uses `StateSymbolFacts.DerivesFromTimeWarpState`. Make the change together with RR-generator-04, which has the same limit.
- **Fix:** delete the policy, and let the analyzer own the rule once RR-generator-04 is fixed.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- Building `timewarp-architecture` against a local package is a check only. Do not change that repository. Report new errors there in `work.md`.

## Review

- Round 1: Done

## Notes

The store resolves each state through GetRequiredService in source/timewarp-state/store/store.cs. Both analyzers checked only the direct base. The old policy ran only for persistent states and allowed nonprimitive structs and enums. The JSON constructor policy remains separate.

TWS0009 checks constructor shape. Explicit defaults let DI call a constructor without a registered service for that argument. Runtime registrations and constructor ambiguity remain application concerns.

## Results

TWS0009 checks every concrete state for a public constructor the store can use, even when the state implements ICloneable or inherits through a cacheable base. It replaces the injectable-constructor policy and rejects required strings, value types and by-reference parameters. TWS0010 and TWS0011 follow the full inheritance chain and check each symbol once. The analyzer documentation explains state creation and links to the TWS0001 tests.

### How to validate

- Smoke — Run `./bin/dev build` and let CI run the Fixie analyzer tests.
- Expect — An indirect state with only internal constructors or required scalar arguments reports TWS0009. A partial, unsealed leaf with the wrong substituted state type reports TWS0010 and TWS0011 once each. Self-constrained abstract bases and valid sealed leaves pass.
- `./bin/dev build` passed with zero warnings and zero errors after correcting two TWA0023 local names.
- `tests/timewarp-state-analyzer-tests/state-implementation-analyzer-tests.cs` compiled. No standalone JARIBU_MULTI guard. CI runs the Fixie cases.
- `tests/timewarp-state-analyzer-tests/state-inheritance-analyzer-tests.cs` compiled. No standalone JARIBU_MULTI guard. CI runs the Fixie cases.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings.

### Fix pass 2

No product change: The failed E2E stage passed on the same product tree as the recorded build. Original coverage stopped at the first purple state GUID check after reload in TestPersistence. The host log omitted the assertion output, so the cause remains unconfirmed.

- Smoke — Run `./bin/dev e2e`. Expect the purple state GUID to survive reload. All 12 Chromium tests passed with zero skips.
- `tests/timewarp-state-devtools-tests/wasm-exporter-tests.cs` has no standalone JARIBU_MULTI guard. CI runs it. SwallowADownInspector deliberately throws the logged inspector-down exception to verify the exporter finishes successfully.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings.

### Local CI retry after Fixie failed to start

No product change: The local CI build passed with zero warnings and errors. The shared .NET resolver pointed Fixie 3.4.0 at a missing executable in task 194. Running `./bin/dev --capabilities` cleared that stale entry. Restoring Fixie from the local package cache repointed it to this claim. Another worktree can change the shared entry again.

- Smoke — With `NUGET_PACKAGES="$PWD/artifacts/nuget-packages"`, run `dotnet tool run fixie timewarp-state-tests --no-build` against the existing CI build. Expect Fixie to start and the state suite to pass. 179 passed and the deliberate SkipExample was skipped.
- `dotnet tool restore --configfile nuget.config` restored all seven manifest tools, including DocFX, which was missing from the offline cache.
- `ganda repo audit --fix` passed 45 checks with zero failures and four warnings.

### Review

- Round 1 (effort 2, roster `general`), reviewed at 2829d930: 0 bugs, 0 suggestions, 0 nits. Disposition: clean. Files are under `review/`.
- The restated goal matches the task. No misread recorded.
- Targeted check, because the record shows the new cases compiled but not run: `dotnet fixie timewarp-state-analyzer-tests --configuration Release --no-build --tests 'StateI*Analyzer_*'` from `tests/` passed all 11 cases.
- Before release: the Copic check below is still outstanding. The release note should name the stricter TWS0009 and the removed public `HaveInjectableConstructor` rule.

### Consumer checks

Used disposable copies under the claim's ignored artifacts directory with the local 12.0.0-beta.27 packages. Neither consumer checkout changed.

- Copic cf6b9620 — `dotnet restore Source/ContainerApps/Web/Web.Spa/Web.Spa.csproj --configfile nuget.config` failed before compilation. Both private Azure feeds returned HTTP 401 (NU1301 and NU1900). Before release, repeat with authenticated feeds and a compatible consumer target. This checkout targets net8.0 and the local package contains only net11.0.
- timewarp-architecture c85954e — `./bin/dev build` passed with zero warnings and errors. Verified the package metadata points to the local feed. No new diagnostics on AuthorizationState or other descendants.
