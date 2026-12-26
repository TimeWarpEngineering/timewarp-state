# RR-channel-11 by grok-4.7 (reviewer-grok)

RR-channel-11 Uphold
The endpoint variable is three constants: `timewarp-state-dev-tools-export.cs` 34, `timewarp-state-dev-tools-wasm.cs` 57, and `add-timewarp-state-dev-tools.cs` 73. The discovery path is two: wasm 59 and `timewarp-state-dev-tools-client-config.cs` 33. The origin-plus-ingest join is three: export `IngestUri` 66–76, export `ManifestIngestUri` 78–88, and wasm `IngestUri` 171–180. `wasm-exporter-tests.cs` 344–350 and `hosting-registration-tests.cs` 331–332 exist to keep those copies equal. timewarp-architecture repeats the same variable as a literal (`constants.cs` 122) because that AppHost does not reference Export. `add-timewarp-state-dev-tools.cs` 93 is a second duplicated name, `TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS`, also declared in `dev-tools-ingest-cors.cs` 36. Wasm already compiles Export files by link (`timewarp-state-devtools-wasm.csproj` 23–26), which is the way to share one parser and one URL builder without a package reference. If the Hosting and inspector projects are deleted, the hosting and CORS copies go with them, and the Export, Wasm, and client-config copies remain.


Status: complete
