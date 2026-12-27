# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3e135ad72649b4fcb4abbf3b80626344c300267d..2829d9304209b5503e73007562284c06bf2c1b55
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the full product diff against base 3e135ad7, the task card, the restated goal, the recorded results, and the original findings in task 186.

TWS0009: the store creates each state with GetRequiredService, and generated code registers states with TryAddTransient<T>, so a public constructor is the right requirement. The parameter check matches how the container behaves: explicit defaults are accepted, while by-reference parameters, required strings and value types are rejected. Service registration is documented as outside the analyzer's reach. No state in source, tests or samples declares a non-public constructor, apart from the analyzer test inputs.

TWS0010 and TWS0011: the shared FindTimeWarpState helper returns the constructed State<T> base, so the type argument is correct after intermediate substitutions. The abstract self-constrained exemption still holds for layered generic bases. Moving to a symbol action reports a partial class once.

Policy removal: no caller of HaveInjectableConstructor remains, and the JSON constructor policy is unchanged. The clone emitter contract row now matches the rule, because the clone planner can call any constructor.

Documentation: the TWS0009 text agrees across the analyzers topic, the cloning topic, the analyzer readme and the persistence sample. The TWS0001 test link points to an existing file.

Tests: the new cases cover ICloneable with a private constructor, an internal constructor, unsuppliable parameters, optional parameters, and a wrong substituted type on a partial unsealed leaf. All 11 cases in the two changed files passed in one targeted run without a build. No findings.
