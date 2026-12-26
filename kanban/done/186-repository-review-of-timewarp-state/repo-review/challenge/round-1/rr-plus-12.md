# RR-plus-12 by grok-4.7 (reviewer-grok)

RR-plus-12 Uphold
`IsInjectableConstructor` accepts a parameterless constructor or one whose parameters are all non-primitive and not `string` (`have-injectable-constructor.cs:20-25`). `Guid`, `DateTime`, and enums are not primitive, so a persistent state's only public constructor of that shape passes `Any`. `CreateStatePolicy` applies this rule only to `[PersistentState]` states (`policies.state-policy.cs:74-85`). The store creates states with `ServiceProvider.GetRequiredService` (`store.cs:148`) after `TryAddTransient<T>` (`state-clone-planner.emit.cs:291`). The container cannot supply `Guid`, `DateTime`, or an enum unless something registers them, which that registration does not. Activation then throws. A second, truly injectable constructor would satisfy `Any` and is outside the stated trigger. No such persistent state showed up in the org checkouts, so the trigger stays constructed. TWS0009 has the wider hole: any public constructor counts (`state-implementation-analyzer.cs:67-88`). Deleting this rule after that analyzer rejects the same constructors matches the finding; until then the policy still rejects primitives and strings.

ORACLE_RESULT: Done

Status: complete
