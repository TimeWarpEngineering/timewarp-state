# RR-channel-01 by gpt-6.3-astra (reviewer-codex)

RR-channel-01 Revise

Violation. With snapshots enabled and the default transaction behavior active, successive successful actions on a captured `State<T>` can emit `state.diff` solely because cloning changed `Guid`.

`state-transaction-behavior.cs:85–114` requires a fresh clone identity and installs the clone before telemetry runs. `state-snapshot-cache.cs:28–34` compares the complete serialized JSON. The recorded serialization experiment confirms that `guid` alone changes that JSON.

The first capture is a snapshot. Disabled transactions, skipped captures and actions without an enclosing state are counterexamples. The proposed global `[JsonIgnore]` also breaks the identity round-trip asserted in `persistence-round-trip-tests.cs:20–39`. Exclude the clone identity from telemetry serialization alone and test a no-op through the real transaction pipeline.


Status: complete
