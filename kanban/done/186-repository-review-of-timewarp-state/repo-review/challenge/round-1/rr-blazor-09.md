# RR-blazor-09 by grok-4.7 (reviewer-grok)

RR-blazor-09 Uphold
Both `timewarp-state.ts:22` and the compiled `timewarp-state.js:6` throw `jsonRequestHandler is not initialized. Add ` with nothing after `Add`. The reference is assigned only in `InitializeJavaScriptInterop`, which `JsonRequestHandler.InitAsync` calls, and `TimeWarpJavaScriptInterop.razor:16-21` calls `InitAsync` only from the first `OnAfterRenderAsync`. `OnAfterRender` does not run during prerender. Commit `1719a689` added the end-to-end wait because `DispatchRequest` threw before that render and the count stayed at 3. Naming `<TimeWarpJavaScriptInterop />` and the first interactive render matches that path.


Status: complete
