# Retire the Policies package

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 211
- 212

This waits until Copic no longer uses `TimeWarp.State.Policies`. Copic runs four of its policies in `Tests/ContainerApps/Web/Web.Architecture.Tests`, with version 11.0.0-beta.83. When it moves to a State release with the tasks above, it deletes those tests and relies on the analyzers.

## Decisions

- Yes. The Policies package is retired, once its useful rules are analyzers and Copic no longer uses it.

## Checklist

- [ ] **RR-plus-16:** Consider deleting the Policies package.
- [ ] **RR-plus-11:** Constructed: `CreateActionSetPolicy` requires the opposite of what the library does.

## What to do

- Compare each policy with the analyzers. Move every rule worth keeping, such as public handlers in a library, into an analyzer with a failing example.
- Delete the package, `tests/test-app-architecture-tests/` and the policy tests of Plus.

If the package stays, add a library mode to the action-set policy, and reject parameter types that the container cannot supply.

## Findings

### RR-plus-16

- **Where:** `source/timewarp-state-policies/`; `tests/timewarp-state-plus-tests/architecture-tests.cs`; `tests/test-app-architecture-tests/architecture-tests.cs`
- **Final wording:** The policies overlap the analyzers in part. Copic uses four of them, so the synthesis statement that only two test projects here use the package is wrong. Fix: Move the rules worth keeping into analyzers with failing examples, migrate Copic, then retire the package (Q2).

### RR-plus-11

- **Where:** `policies/policies.action-set-policy.cs:17-26`; `policies/policies.action-policy.cs:6,71-73`;
  `policies/policies.action-handler-policy.cs:42-54`
- **Final wording:** The policy demands internal action sets without asking whether the assembly is an application or a library. Plus would fail it. Copic, an application, does call it. Fix: A library mode, like the one the handler policy has. Not needed if the package is retired (Q2).

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T35 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
