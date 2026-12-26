# Define the endpoint names and URL rules once, and delete unused export code

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 203

## Checklist

- [ ] **RR-channel-09:** Constructed: a malformed endpoint is accepted without an error.
- [ ] **RR-channel-11:** Define the endpoint names and URL rules once.
- [ ] **RR-channel-15:** Delete code that nothing uses, and checks that run twice.

## What to do

- One file in Export holds the variable name, the discovery path, the http(s) check and the URL builder. Wasm links it, as it already links others. Each reader keeps its own way to fail.
- Delete the unused Wasm registration method and assembly marker, and the second filter in the server exporter. Keep the environment fallback.

## Findings

### RR-channel-09

- **Where:** `export/timewarp-state-dev-tools-export.cs:46-52,96-99`; `wasm/timewarp-state-dev-tools-wasm.cs:222-243`
- **Final wording:** `localhost:5288` parses as an absolute address with the scheme `localhost`. The server accepts it and then fails silently, and the browser rejects it. Fix: One http(s) check shared by all readers. Each keeps its own way to fail.

### RR-channel-11

- **Where:** `export/timewarp-state-dev-tools-export.cs:34,66-88`; `export/timewarp-state-dev-tools-client-config.cs:33,76-77`;
  `wasm/timewarp-state-dev-tools-wasm.cs:55-59,171-243`; `hosting/add-timewarp-state-dev-tools.cs:73,93`
- **Final wording:** The variable is declared three times, the discovery path twice, and the URL join three times. Tests exist only to keep them equal. Fix: one linked file. The Hosting copies go with RR-channel-10.
- **Fix:** one file in Export with the names, the parser and the URL builder, linked into Wasm the way `inspector-capture.cs` already is.

### RR-channel-15

- **Final wording:** The wasm convenience registration and the assembly marker are unused, and two checks run twice. The environment fallback and the project registration are in use on purpose. Fix: Delete the first two. Keep the filter in the span mapping and drop the one in the server exporter. Resolve type information once.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T16 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
