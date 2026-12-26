# RR-plus-08 by gpt-6.3-astra (reviewer-codex)

RR-plus-08 Revise

**Corrected claim — Violation, produced.** A second navigation during `PushRouteInfo` can associate an earlier URL with a later document title and potentially truncate newer stack entries. `route-state.push-route-info.cs:41–47,55–61` captures the URI before asynchronous interop. `document-title.js` reads the title later. The normal `TwPageTitle` first-render path is used by `timewarp-dev-tools-app` in `TimeWarpPage.razor:149,295–297`.

`route-state.truncate-to.cs:29–39` preserves an existing title when the incoming title is empty, so an interop failure alone does not establish the mismatch. Read URL and title together and discard stale results before mutating the stack. Test navigation during interop, including a newer entry already committed.


Status: complete
