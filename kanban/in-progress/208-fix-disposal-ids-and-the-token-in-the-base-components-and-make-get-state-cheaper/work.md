## Session

Task 208 implementation in the claimed worktree after task 207.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:16:23Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ccc3070b-409f-4e46-90f3-abdfd310975d, max-turns 120, artifacts verdict.json — 2026-12-27T04:18:08Z

## Goal (implementer restatement)

Fix disposal, ids and the token in the base components, and make `GetState` cheaper

- **RR-blazor-06:** Constructed: `TimeWarpStateInputComponent` skips the disposal of `InputBase`.
- **RR-blazor-07:** Constructed: two generic inputs can share an `Id`, and the second never subscribes.
- **RR-blazor-08:** Constructed: reading `CancellationToken` after disposal throws.
- **RR-blazor-15:** `GetState` repeats work on every read, and its documentation has drifted.
- `TimeWarpStateInputComponent`: override `Dispose(bool)` instead of listing `IDisposable` again, and count ids by name, so two generic inputs never share one.
- Store the cancellation token once, so reading it after disposal does not throw.
- In `Subscriptions.Add`, check for the key before building the entry. Delete `timewarp-state-component.md` and correct the Design example.
- **Fix:** remove `IDisposable` from the list and override `Dispose(bool)` to remove the subscriptions, then call the base method.
- **Fix:** count per name, as `TimeWarpStateComponent` does, in one shared helper. Delete the public `InstanceCounter` class.
- **Fix:** read the token once in the constructor and return the stored value. A stored token still reports that it is cancelled.
- **Fix:** delete the render-kind call from both `GetState` methods. In `Subscriptions.Add`, check for the key before building the entry (that file belongs to `core`).
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Verified both parameter paths observe render kind before reading state. Task 207 already removed the stale Design example. Add the selector form to the current Design region.

## Results

Blazor inputs now unsubscribe through the InputBase disposal hook. Both base classes allocate ids from one atomic counter per type name, so closed generic inputs subscribe independently. Components retain their cancelled token after disposal. Repeated state reads skip render-kind observation and allocate a weak reference only for a new subscription. Removed the obsolete sidecar and documented the property selector. The public InstanceCounter and input's direct Dispose method are gone. Callers can dispose inputs through IDisposable.

### How to validate

- Smoke — Render a component and dispose its renderer. Subscribe two closed forms of one input to the same state, read twice, notify, dispose one and notify again.
- Expect — The component token reports cancellation. Each input receives one initial notification and only the surviving input receives the next one.
- `./bin/dev build` passed with zero warnings and errors after fixing naming and using diagnostics.
- The Fixie files below lack the `#if !JARIBU_MULTI` guard. CI runs them. Local smoke via `dotnet run --file /tmp/tw208-smoke.cs` invoked the compiled public cases sequentially and awaited async results. The temporary reflection runner emitted trimming warnings.
- `input-lifetime-tests.cs` passed 1 case covering distinct ids, repeat reads, virtual disposal and independent removal.
- `render-reason-tests.cs` passed 1 renderer case including token access after disposal.
- `subscriptions-tests.cs` passed 2 cases covering concurrent removal and dead weak references.
- `register-render-trigger-tests.cs` passed 9 selector cases.
- `ganda repo audit --fix` passed with 45 checks, zero failures and four notices covering build-code-style, kanban-landed (active task 198), pull-request-id-token and written-paths.

### Review disposition

- Round 1, effort 2, roster `general`, commit 6bfff0799ea29ab812b9e58100d788a3866b87c4.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- The restated goal matches the task. No misread.
- Files: `review/review-framework.md` and `review/round-1/` (written by the host).
