# Make loading and saving report their outcome, and never undo a finished action

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 190
- 196

## Checklist

- [ ] **RR-x-04:** The save does not know that the load failed or was not possible.
- [ ] **RR-x-02:** Work that runs after a successful handler can undo what the handler did.
- [ ] **RR-core-05:** Constructed: first action on an unread persistent state runs before its load finishes.
- [ ] **RR-x-07:** Test the store's lifetime rules with the real store.
- [ ] **RR-consumers-04:** Eight test app pages are opened by no test.

## What to do

- Return a closed enum from the load: loaded, nothing stored, storage not available, unreadable. The save reads it.
  - Not available (prerender): no error and no save.
  - Unreadable: log an error, and copy the raw text to a second key before the first save.
- Catch and log around the save, and per subscriber in the render loop. Then a full browser storage or a throwing render check no longer undoes the action.
- Write the rule in the Design region of `core/assembly-marker.cs`: work after `next` must not throw.
- Delete the unreachable catch in `state-initialization-pre-processor.cs`, and wait for the load when the first action creates the state (RR-core-05).

**Tests:** add an in-memory storage double to `tests/client-integration-tests/`. Cover an entry that cannot be parsed, a storage service that throws, and three subscribers where the second throws. Add an end-to-end test for `ServerSidePersistenceTestPage`.

## Findings

### RR-x-04

- **Where:** `core/store/store.cs:164-178`; `core/features/state-initialization/state-initialization-pre-processor.cs:8-9,63-67`;
  `plus/features/persistence/services/persistence-service.cs:52-101`;
  `plus/features/persistence/state-initialized-notification-handler.cs:34-46`;
  `plus/features/persistence/pipeline/persistent-state-post-processor.cs:75-122`
- **Final wording:** The continuation logs the fault and completes, so nothing downstream learns of it (`store.cs:164-178`). The enum of outcomes stands as written in synthesis.
- **Fix:** return the outcome as a closed enum and let the save read it.
  - Not available: no error and no save.
  - Unreadable: log an error and copy the raw text to a second key before the first save. Nothing is lost, and saving still works.
  - The pre-processor keeps going in both cases, so its unreachable catch and that Design sentence can go. This is option (b) of RR-core-04. Option (a), failing the action, would break every prerendered page.

### RR-x-02

- **Where:** `core/features/pipeline/state-transaction-behavior.cs:112-141`; `core/subscriptions.cs:102-126`;
  `blazor/features/render-subscriptions/render-subscriptions-post-processor.cs:55-80`;
  `plus/features/persistence/pipeline/persistent-state-post-processor.cs:75,96-122,163`
- **Final wording:** Rendering and saving run inside the transaction, so their exceptions undo a finished action. The failed save is the case that happens. No render check that throws was found.
- **Fix:** catch and log in both places. The render loop catches per subscriber and treats that component as needing a render. The save catches around the write. Then state the rule for host behaviors in the Design region: work after `next` must not throw.

### RR-core-05

- **Where:** `source/timewarp-state/features/state-initialization/state-initialization-pre-processor.cs:42-43,70`;
  `source/timewarp-state/features/pipeline/state-transaction-behavior.cs:84`
- **Final wording:** Order 200 runs before the state exists, so there is no task to wait for (`state-initialization-pre-processor.cs:42-43,70`). Fix: look for the task again after creation, or call `GetState` and then wait.
- **Fix:** check for the task again after the transaction behavior has created the state, or let the pre-processor call
  `GetState(Type)` and then wait. Task 109 (M5) chose not to create the state there, and gives no reason in the text read.

### RR-x-07

- **Where:** `tests/timewarp-state-tests/pipeline/state-transaction-behavior-fakes.cs:20-43`;
  `tests/timewarp-state-tests/pipeline/state-initialization-pre-processor-tests.cs:63-87`; `tests/timewarp-state-telemetry-tests/recording-store.cs`;
  `tests/client-integration-tests/infrastructure/`
- **Final wording:** Some lifetime cases are not tested: removal during an action, a failed initialization, and a new clone with equal data. The fakes explain only part of it. Fix: Focused tests with the real store and an in-memory storage double. Do not add telemetry to `test-app-client`, because that changes the app the end-to-end tests run.

### RR-consumers-04

- **Where:** `tests/test-app/test-app-client/pages/`: `should-render-test-page/`, `should-render-state-triggers-test-page/`, `ActiveActionsPage.razor`, `CustomInputExamplePage.razor`, `ServerSidePersistenceTestPage.razor`, `WasmWeatherForecastsPage.razor`, `ServicesPage.razor`; and `features/clone-test/pages/ClonablePage.razor`
- **Final wording:** No test opens the eight pages. `ServerSidePersistenceTestPage` gets a test first, because RR-x-04 needs one. The other pages are decided one by one in that task.
- **Fix:** decide per page. Write an end-to-end test for `ServerSidePersistenceTestPage`, because RR-plus-02 needs one. For render decisions, point a test at sample 06 or at these pages, and delete the other set. Delete the rest unless someone uses them.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T9 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
