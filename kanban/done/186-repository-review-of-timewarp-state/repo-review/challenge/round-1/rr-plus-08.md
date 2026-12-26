# RR-plus-08 by grok-4.7 (reviewer-grok)

RR-plus-08 Revise
`PushRouteInfo` snapshots `NavigationManager.Uri` at `route-state.push-route-info.cs:41`, then awaits `import` and `getDocumentTitle` (`:55-61`) before `TruncateTo` or `Push` (`:44-47`). Those are two browser calls, and the URI is not read again. `TwPageTitle` sends this on first render, and `timewarp-dev-tools-app` `TimeWarpPage.razor` uses `TwPageTitle` on its pages, so a second navigation during that wait is ordinary use, not a setup no org app has. `getDocumentTitle` returns whatever `document.title` is at the later call, so the stored pair can be the first URL with the later title. A non-empty title replaces a stored one (`route-state.truncate-to.cs:29-39`). If that URL is already on the stack, `TruncateTo` also pops every entry above it. An empty title does not replace a stored one, so a failed script call is not this mismatch. Reading `location.href` and `document.title` in one JavaScript call keeps the pair consistent. Bailing out when `NavigationManager.Uri` changed avoids the mismatch, and it can also drop a first visit that never got recorded.
Corrected claim: Violation. `PushRouteInfo` can store one page's URL with another page's title, and can pop newer entries, when the user navigates again during its two JavaScript calls. `TwPageTitle` in `timewarp-dev-tools-app` runs that path. Read the href and the title in one script call.


Status: complete
