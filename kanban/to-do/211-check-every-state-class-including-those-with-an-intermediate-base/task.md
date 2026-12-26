# Check every state class, including those with an intermediate base

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-generator-04:** Constructed: TWS0009 accepts a state the store cannot create.
- [ ] **RR-generator-12:** TWS0010 and TWS0011 skip states that derive from an intermediate base.
- [ ] **RR-generator-13:** Documentation drift for TWS0001 and TWS0009.
- [ ] **RR-plus-12:** Constructed: the injectable-constructor policy accepts constructors that the container cannot call.

## What to do

- TWS0009 requires a public constructor on every concrete state, and rejects parameter types that the container cannot supply, such as `Guid` or an enum.
- TWS0010 and TWS0011 walk the whole base chain, so states with an intermediate base are checked.
- Correct the TWS0009 text in the same change, and correct or delete the TWS0001 page.

These rules can report new errors in org repos. Build `timewarp-architecture` and Copic against a local package before releasing.

## Findings

### RR-generator-04

- **Where:** `analyzer/state-implementation-analyzer.cs:1-12,52,67-88`; `source/timewarp-state/store/store.cs:148`
- **Final wording:** The container needs a public constructor, and TWS0009 accepts an internal one or `ICloneable`. Fix: require a public constructor on every concrete state, at any depth.
- **Fix:** require a public constructor on every concrete state, at any depth of inheritance, with no `ICloneable` exception. Rewrite the message and Purpose
  around creation. `HaveInjectableConstructor` in `source/timewarp-state-policies/` already states most of this rule at test time.

### RR-generator-12

- **Where:** `analyzer/state-inheritance-analyzer.cs:53-63`
- **Final wording:** The rule stops at the first base type, so `CacheableWeatherState` and `AuthorizationState` are not checked. Fix: walk the chain and take the type argument from `State<T>`.
- **Fix:** a symbol action that uses `StateSymbolFacts.DerivesFromTimeWarpState`. Make the change together with RR-generator-04, which has the same limit.

### RR-generator-13

- **Where:** `analyzer/timewarp-state-action-analyzer.cs.md`; `documentation/topics/analyzers.md:78-86`; `documentation/topics/cloning.md:96`
- **Final wording:** The TWS0001 page names a test file that does not exist. The TWS0009 topics mostly match today's rule. Fix: Correct or delete the TWS0001 page. Change the TWS0009 text together with RR-generator-04.

### RR-plus-12

- **Where:** `policies/have-injectable-constructor.cs:20-25`
- **Final wording:** `Guid`, `DateTime` and enums pass the policy although the container cannot supply them. The rule should move into TWS0009 with RR-generator-04 (Q2).
- **Fix:** delete the policy, and let the analyzer own the rule once RR-generator-04 is fixed.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.
- Building `timewarp-architecture` against a local package is a check only. Do not change that repository. Report new errors there in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T24 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
