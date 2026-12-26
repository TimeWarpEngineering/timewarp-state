# RR-delivery-11 by grok-4.7 (reviewer-grok)

RR-delivery-11 Revise
`AssertLayout` in `tests/timewarp-state-packaging-tests/nupkg-content-tests.cs:129-172` requires named entries for each known package id, rejects any `lib/` entry in `TimeWarp.State.DevTools.App` (`:157-158`), and throws for an unknown id (`:169-170`). An extra file in a known package still passes. The archives at lines 61 and 69 are parser fixtures: each plants `contentFiles/any/net11.0/tsconfig.json` as JSONC so `HasAssetPair` can show that file is not a static-web-asset manifest (Design, lines 14-16). They never call `AssertLayout`. `packaged-devtools-app-tests.cs:255` rejects a `tsconfig.json` under the DevTools tools path only, so a `contentFiles` entry in `TimeWarp.State.Blazor` still gets through this suite. The nuspec allow-list checks dependency ids, not packed paths.
Corrected claim: Opportunity. Compare each real nupkg's entry list with a checked-in list and fail when a file appears or disappears. Fingerprinted names (a hash before `.lib.module.js`) need a pattern. Keep the JSONC fixtures. The list should reject `contentFiles/` in `TimeWarp.State.Blazor`.


Status: complete
