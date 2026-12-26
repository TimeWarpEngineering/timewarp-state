# RR-channel-09 by gpt-6.3-astra (reviewer-codex)

RR-channel-09 Revise

Opportunity, constructed. The server accepts an absolute URI with an unsupported HTTP transport scheme, while the browser rejects it.

For `localhost:5288`, the recorded URI experiment establishes that both server registrations pass `Uri.TryCreate` at `timewarp-state-dev-tools-export.cs:46–52,96–99`. Sending subsequently fails. The exporter throws during registration and the manifest registration returns early only for a genuinely non-absolute input. `timewarp-state-dev-tools-wasm.cs:222–243` explicitly restricts schemes and strips paths.

The server’s Design region requires an absolute URI, which this input satisfies. Both observed AppHosts supply endpoint URLs. Share HTTP(S) validation across readers, preserve their distinct failure policies, and test unsupported schemes, malformed values and path handling separately.


Status: complete
