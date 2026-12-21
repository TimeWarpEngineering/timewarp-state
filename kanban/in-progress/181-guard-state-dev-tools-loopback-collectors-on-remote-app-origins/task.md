# Guard State DevTools loopback collectors on remote app origins

## Description

A remotely hosted Blazor WebAssembly app can advertise an Aspire collector that is reachable only from the app host. With TimeWarp.State DevTools beta.15, the Debug build at `https://arch.timewarp.work` runs with the Development environment behind Caddy and Aspire. Its `GET /_timewarp/state-devtools` advertises `http://localhost:46617`. After a WASM action, the browser attempts `POST /ingest/spans` against the visitor's own loopback interface and Chromium prompts for local network access.

## Requirements

- In `MapTimeWarpStateDevToolsClientConfig`, return HTTP 204 when the configured collector is loopback and the app origin is non-loopback. Use the app origin seen by the browser, including when forwarded host handling supplies it behind a reverse proxy.
- In `ResolveEndpointAsync`, resolve to null and leave the exporter unconfigured when the advertised collector is loopback and the WebAssembly app origin is non-loopback. This also covers a browser loading an older server's advertised configuration.
- Cover localhost, IPv4 loopback, and IPv6 loopback. Preserve loopback collectors on loopback app origins, legitimate remote collector URLs, and existing behavior when no endpoint is configured.

## Checklist

- [ ] Add the server advertisement guard and prove the remote origin receives HTTP 204 for local collectors.
- [ ] Add the browser resolution guard and prove a remote origin receiving a loopback advertisement initializes no exporter.
- [ ] Add regression coverage for localhost, IPv4 loopback, IPv6 loopback, local development, remote collectors, and unset configuration.

## Session

- Created: 01a2985b-3f35-7673-af8f-42eb726eba7f (2026-12-21)
