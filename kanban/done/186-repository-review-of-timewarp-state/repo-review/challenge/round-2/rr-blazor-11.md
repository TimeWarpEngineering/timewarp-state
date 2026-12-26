# RR-blazor-11 by gpt-6.3-astra (reviewer-codex)

RR-blazor-11 Revise

Opportunity. Consolidate the six render flags into an explicit pending reason and a narrowly scoped parameter-render veto. Preserve subscription precedence and asynchronous lifecycle renders.

The unequal resets are confirmed at `timewarp-state-component.cs:149–154` and `timewarp-state-component.render-mode.cs:40–53`. The rejected-trigger flag and parameter-check flag can outlive the operations that set them. The private cascading-parameter omission has a separate cause at `timewarp-state-component.check-complex-parameter-changed.cs:44–49`, where reflection enumerates public properties only.

The veto must expire when the synchronous invocation of `base.SetParametersAsync` returns its task, including exceptional exits. Holding it through asynchronous completion could suppress loaded data or an independent subscription render. `subscriptions.cs:113–116` also shows why the subsequent `ReRender()` must preserve a pending subscription reason. A request without a stored reason can retain event classification.

The proposed simplification is sound with those qualifications. Add renderer-based tests for asynchronous initialization, unchanged parameters, and subscription requests during lifecycle work.


Status: complete
