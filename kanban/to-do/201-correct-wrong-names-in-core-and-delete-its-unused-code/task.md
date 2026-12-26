# Correct wrong names in core and delete its unused code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 198

## Checklist

- [ ] **RR-core-06:** `ExceptionNotification.RequestName` never holds the request name.
- [ ] **RR-core-07:** Two log event names are copies of another event's name.
- [ ] **RR-core-08:** Constructed: catalog arguments can be changed without an error.
- [ ] **RR-core-10:** Delete `GetComponentOrder` and the process-wide manifest it reads.
- [ ] **RR-core-11:** Delete unreachable and unused code.
- [ ] **RR-core-12:** The no-Blazor test claims to catch unused references and cannot.

## What to do

- Pass `typeof(TRequest)`, so `ExceptionNotification.RequestName` holds the request.
- Give events 202 and 705 their own names.
- Delete `GetComponentOrder` and the items listed under RR-core-11.
- Correct the Design region of the no-Blazor test: the package allow-list test is the one that catches an unused reference.
- Add table-driven tests that record how catalog arguments are converted. Do not change the conversion.

## Findings

### RR-core-06

- **Where:** `source/timewarp-state/features/pipeline/state-transaction-behavior.cs:157`;
  `source/timewarp-state/features/pipeline/exception-notification.cs:2-3,20`
- **Final wording:** `nameof` on the behavior gives `StateTransactionBehavior`, never the request (`state-transaction-behavior.cs:153-159`). Fix: pass `typeof(TRequest)`.
- **Fix:** carry the request type (`typeof(TRequest)`) and drop the string, so the wrong value cannot be written.

### RR-core-07

- **Where:** `source/timewarp-state/event-ids.cs:38,67`
- **Final wording:** Events 202 and 705 carry the names of 201 and 707 (`event-ids.cs:37-38,67-69`). The numeric ids are right, so only filters by name are affected.
- **Fix:** derive the name from the field, or correct the two strings.

### RR-core-08

- **Where:** `source/timewarp-state/features/action-catalog/action-catalog-arguments.cs:79-83,91,98-101`
- **Final wording:** The converter follows its own Design region but is wider than the generated schema: it rounds fractions, accepts undefined enum numbers and turns UTC dates into local time. No org caller sends these. Fix: Table-driven tests that record the cases. Stricter rules only if a conversion contract asks for them.

### RR-core-10

- **Where:** `source/timewarp-state/extensions/service-collection-extensions.log-timewarp-state-middleware.cs:6-10,56-66`;
  `source/timewarp-state/features/pipeline/pipeline-behavior-registry.cs:24-45`
- **Final wording:** The method ignores the collection it is given and reads a process-wide snapshot. Its only caller is a test. The two test app hosts take the new logger shape.
- **Fix:** delete `GetComponentOrder` and the static snapshot. Make the parser return its result, and make the logger an
  extension of `ILogger` that takes the JSON. Update the two test app hosts.

### RR-core-11

- **Where:** - `extensions/timewarp-state-options.cs:39`: `UseRouting` has no reader in this repository.
  - `extensions/timewarp-state-options.cs:58-89`: the validator's checks cannot fail in normal use.
    `AddTimeWarpState` fills an empty assembly list first, a null list throws earlier at `.Any()`, and
    `JsonSerializerOptions` is get-only. Only a null service collection reaches the custom exception.
  - `store/store.cs:27,34,51-52`: two fields are assigned and never read.
  - `store/store.cs:152-162`: the lost-race branch sits inside the per-type lock. Only a state whose `Initialize`
    re-enters `GetState` for its own type could reach it.
  - `subscriptions.cs:69-75,254-281`: `Equals` and `GetHashCode` on a scoped service, and equality operators on a private
    struct. Nothing compares either. The Design region says they stay "so they keep compiling".
  - `event-ids.cs:30,50,55-57`: five event ids have no use under `source/`.
  - `timewarp-state.csproj:28,63,81-83`: a property set to itself, a grant to an assembly that does not exist, and
    three folders with no files.
  - `timewarp-state.csproj:34` and `global-usings.cs:12,21,27,31`: JetBrains.Annotations and three `System` namespaces with
    no use found by a name search. `global-suppressions.cs` is empty.
- **Final wording:** The challenger traced each item and found no reader or caller. The one reachable check (a null service collection) can go with the rest.
- **Fix:** delete them. Confirm the usings with a build.

### RR-core-12

- **Where:** `tests/timewarp-state-tests/architecture/no-blazor-dependency-tests.cs:6-8`
- **Final wording:** An unused reference is not written to the assembly manifest, so the test cannot see it. The nuspec allow-list test does. Fix: correct the Design region and name that test.
- **Fix:** correct the Design region and name the allow-list test as the check for leftovers.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T13 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
