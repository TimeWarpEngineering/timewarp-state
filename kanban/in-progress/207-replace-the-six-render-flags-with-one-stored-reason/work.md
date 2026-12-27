## Goal (implementer restatement)

Replace the six render flags with one stored reason
- **RR-blazor-11:** Replace six render flags with one stored reason and one narrow veto.
- **RR-blazor-02:** Constructed: after a render trigger returns false, the component drops its next render.
- **RR-blazor-03:** Constructed: a parameter-check override can lose the render after an async load, and misses private cascading values.
- **RR-blazor-04:** `RenderReason` cannot report three of its eight values.

- Store one pending reason. A subscription reason must survive the `ReRender()` call that follows it.
- The parameter veto ends when the synchronous call returns its task, also after an exception.
- Remove each `RenderReason` value that cannot be observed, or give it a meaning that a test can see.
- Read private cascading parameters too. That is a separate cause (RR-blazor-03).

Update the sample 06 page, which describes today's reasons. Test a rejected trigger followed by an ordinary event.

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

2026-12-27, task 207 implementer. Verified the six flags, public-only lookup and stale reason descriptions in the claimed tree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:15:03Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:15:46Z
- Evidence gate: parked at the evidence gate: 1 of 1 changed UI files are not covered yet: missing / (evidence/page.png)
- Resumed 2026-12-27. Renamed the unchanged sample 06 capture to `evidence/page.png` for route `/` and verified both references.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:40:00Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 03ba0e85-3a15-4724-96bd-939ccab2b8d8, max-turns 120, artifacts verdict.json — 2026-12-27T01:43:01Z

## Results

TimeWarpStateComponent now carries one pending render reason and limits the parameter veto to the synchronous call to Blazor. A rejected trigger leaves the next event free to render, and async loads can repaint even when the first pass bypasses ShouldRender. Parameter checks include private cascading properties. All eight public categories remain available. Sample 06 shows how accepted triggers differ from unfiltered subscriptions.

[Sample 06 after swapping the label, ticking and incrementing](evidence/page.png)

### How to validate

- Smoke — Run sample 06 with `dotnet run --project samples/06-render-control/wasm/sample-06-wasm/sample-06-wasm.csproj --launch-profile http --no-build -c Release --urls http://localhost:15207`. Open / and click Swap label, Tick once, then Increment count.
- Expect — The guarded child reports ParameterChanged for Label. Tick updates only the every-change card. Increment shows Subscription and RenderTrigger respectively. Playwright verified the final categories and captured the page.
- `./bin/dev build` passed after fixing analyzer diagnostics and test service registration.
- Both edited Fixie files lack the `#if !JARIBU_MULTI` guard. CI runs them through Fixie. For local smoke coverage, `dotnet run --file /tmp/tw207-smoke.cs` invoked the compiled public test methods sequentially and awaited async results. All 23 passed.
- `parameter-change-tests.cs` passed 8 cases including veto cleanup after a thrown assignment.
- `render-reason-tests.cs` passed 1 renderer case covering private cascades, async completion, explicit requests, subscriptions and a rejected trigger followed by an event.
- `register-render-trigger-tests.cs` passed 9 selector cases.
- `capture-render-caller-tests.cs` passed 5 caller diagnostics cases.
- `ganda repo audit --fix` passed on resume with 45 checks passed, zero failures and four warnings (build-code-style, kanban-landed for active task 200, pull-request-id-token and written-paths).

## Review

- Round 1: Blocked — open M1, M2, M3
