# RR-delivery-11 by gpt-6.3-astra (reviewer-codex)

RR-delivery-11 Revise

`nupkg-content-tests.cs:129–172` rejects unknown package IDs and forbids `lib/` entries in DevTools.App. The fixtures at lines 61 and 69 exercise JSONC parsing independently of layout validation. The cached Blazor beta.26 package nevertheless contains `contentFiles/any/net11.0/tsconfig.json`, despite the removal target in `timewarp-state-blazor.csproj:57–61`.

Corrected claim — Opportunity. The layout assertions permit unexpected files in known packages, including Blazor’s `tsconfig.json`. Validate permitted package entries with patterns for variable names, explicitly reject unintended Blazor content files, and retain the JSONC parser fixtures.


Status: complete
