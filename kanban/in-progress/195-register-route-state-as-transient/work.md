## Session

- Implementation: 01a2b4a8-4ebe-7643-8860-ff1d963a5309 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:25:21Z

## Goal (implementer restatement)

- Register `RouteState` as transient.
- RR-x-06: Constructed: after a reset, the store can get the old `RouteState` object back.
- Use `TryAddTransient` in `plus/extensions/service-collection-extensions.cs:25`.
- `RouteStackLocationReconciler` stays scoped.
- Test with a reset before the first routing action, then check the token that the generated `PushRouteInfo` passes.
- `ChangeRoute` ignores its token, so it cannot show the fault.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Notes

Verified that Store removes and cancels the cached state, then resolves it from DI on the next access. The generated dispatch passes the state token when no external token is supplied. PushRouteInfo forwards it to JS, while ChangeRoute ignores it.

## Results

Register RouteState as transient so resetting the store before the first routing action gives the next PushRouteInfo call a fresh cancellation token. Keep RouteStackLocationReconciler scoped so navigation retains one subscription per scope. The regression test uses the real store and checks the token received by a fake sender.

### How to validate

- Smoke — Resolve RouteState, reset the store before dispatching any routing action, then resolve RouteState again in the same scope and call PushRouteInfo.
- Expect — The second state is a different instance and the sender receives one push with a cancellable token that has not been cancelled.
- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 variable names.
- `tests/timewarp-state-plus-tests/features/routing/push-route-info-tests.cs` compiled. This Fixie test file has no `#if !JARIBU_MULTI` guard and runs in CI.
- `ganda repo audit --fix` passed with 46 checks passed, zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).
