# Make sending to the viewer reliable, and log when it fails

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 189

## Checklist

- [ ] **RR-channel-04:** The one-time manifest post can be sent before the inspector is listening, and is then lost.
- [ ] **RR-channel-05:** The server exporter's own posts show up in the app's traces.
- [ ] **RR-channel-07:** Constructed: one large batch is dropped whole.
- [ ] **RR-channel-12:** Log when the inspector cannot be reached or refuses data.

## What to do

- Retry the manifest in the background for a short, limited time. Startup then no longer waits for it.
- Wrap each server export in `SuppressInstrumentationScope`.
- Split a batch by size before sending, and keep the byte limit beside `IngestSchema`. Task 048 in `timewarp-dev-tools` asks for this too.
- Log the first failure with its status or exception, then stay quiet until sending works again. A normal shutdown logs nothing.

## Findings

### RR-channel-04

- **Where:** `hosting/add-timewarp-state-dev-tools.cs:177-190,254`; `export/dev-tools-manifest-publisher.cs:57-89`
- **Final wording:** The manifest is posted once, and is lost if the viewer is running but not yet listening. The race was not observed. The host that does this is `timewarp-architecture`. Fix: An HTTP health check on the viewer resource that host uses, and a short background retry. The two-second limit is intended.

### RR-channel-05

- **Where:** `export/dev-tools-span-exporter.cs:109-117`
- **Final wording:** The exporter sends without `SuppressInstrumentationScope`, and `timewarp-architecture` traces outgoing HTTP. Fix: open that scope around the send.
- **Fix:** open the same scope around the send.

### RR-channel-07

- **Where:** `export/timewarp-state-dev-tools-export.cs:56-63`; `wasm/dev-tools-wasm-exporter.cs:148-157`;
  `source/timewarp-state-devtools/span-ingest-endpoint.cs:28,54-57`
- **Final wording:** A body over 1 MiB gets a 413 and every span in it is lost. Fix: split the batch by size before the post.
- **Fix:** split a batch by size before sending. Keep the byte limit beside `IngestSchema`, so both sides use one number.

### RR-channel-12

- **Where:** `export/dev-tools-span-exporter.cs:117-122`; `export/dev-tools-manifest-publisher.cs:78-88`;
  `wasm/dev-tools-wasm-exporter.cs:132-134,160-162,179-184`; `telemetry/state-snapshot-recorder.cs:98-117`
- **Final wording:** The three HTTP senders hide a failed or refused post. The other catches listed cover mapping, shutdown or skipped snapshots. Fix: Log the first failure with its status or exception, stay quiet on shutdown and repeats, and log the recovery.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T15 of the repository review in task 186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
