# Correct the JavaScript interop messages and stop printing payloads

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 194

## Checklist

- [ ] **RR-blazor-09:** The JavaScript error for a missing interop component is cut off.
- [ ] **RR-blazor-10:** "Request Handled" is logged before the action finishes.
- [ ] **RR-blazor-12:** Stop writing every JavaScript dispatch and its payload to the browser console.

## What to do

- Finish the error text: add `<TimeWarpJavaScriptInterop />`, and wait for the first interactive render.
- Await the action, then log "Request Handled".
- Delete the log line that prints each payload, and rebuild the script. Keep `logger.js`, because two other repositories import it.

## Findings

### RR-blazor-09

- **Where:** `blazor/wwwroot/typescript/timewarp-state.ts:22`, and the compiled `wwwroot/js/timewarp-state.js:6`
- **Final wording:** The text ends after `Add` in both the source and the shipped script. Fix: name `<TimeWarpJavaScriptInterop />` and the first interactive render.
- **Fix:** name `<TimeWarpJavaScriptInterop />`, and say that it must finish its first interactive render.

### RR-blazor-10

- **Where:** `blazor/features/javascript-interop/json-request-handler.cs:115-117`
- **Final wording:** The line is written right after the send starts (`json-request-handler.cs:115-117`). Fix: await, then log.
- **Fix:** make the method async, await the send, then log.

### RR-blazor-12

- **Where:** `blazor/wwwroot/typescript/timewarp-state.ts:28`; `blazor/wwwroot/typescript/logger.ts`;
  `blazor/wwwroot/typescript/TimeWarp.State.Blazor.lib.module.ts:15,20,23,27,32,36,41,45,50`
- **Final wording:** Every JavaScript dispatch prints its payload to the browser console. The payloads found are counter amounts, not user data. Fix: Remove the dispatch log line and rebuild the script. Keep `logger.js`: both external hosts and the test app import it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T22 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
