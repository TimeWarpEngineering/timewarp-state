# RR-blazor-01 by grok-4.7 (reviewer-grok)

RR-blazor-01 Uphold
The removal target is `AfterTargets="CompileTypeScriptWithTSConfig"` in `timewarp-state-blazor.csproj`. `Microsoft.TypeScript.MSBuild` 7.0.1 defines `RunTscCompile` and does not define `CompileTypeScriptWithTSConfig`. The SDK file that depends on the old name is imported only when `EnableTypeScriptNuGetTarget` is true, and the 7.0.1 props do not set that property, so the hook never runs. The Razor static-web-asset SDK includes `**\*.json` as `Content`, and `IncludeContentInPack` packs `Content` unless `Pack` is false. The cached `12.0.0-beta.26` nuspec lists `contentFiles/any/net11.0/tsconfig.json` with `buildAction="Content"`, and the same entry is in beta.19 and beta.21 through beta.25. `RunTscCompile` puts every `Content` item named `tsconfig.json` into `_TypeScriptConfigFiles` and runs `tsc -p` once per item. The project-directory fallback runs only when that list is empty. `timewarp-architecture` `web-spa.csproj` excludes `contentFiles` for this reason. `<Content Update="tsconfig.json" Pack="false" />` matches the pack condition `%(Content.Pack) != 'false'`.


Status: complete
