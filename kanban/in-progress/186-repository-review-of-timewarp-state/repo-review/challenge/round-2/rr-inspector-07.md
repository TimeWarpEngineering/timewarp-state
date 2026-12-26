# RR-inspector-07 by gpt-6.3-astra (reviewer-codex)

RR-inspector-07 Revise

Violation, constructed. An otherwise accepted span with `StartTimeUnixMilliseconds > 253402300799999` throws during mapping. Earlier accepted spans remain stored and the request can return 500. A non-truncated snapshot containing duplicate object keys can throw during tree or diff rendering and terminate the affected circuit.

`span-ingest-endpoint.cs:90–102,132–134` confirms the partial write and upper-bound failure. Nonpositive timestamps become Unix epoch, contradicting the original unrestricted range claim. `state-tree.cs:29–37,112–128` and `state-diff.cs:45–71,199–218` expose the deferred duplicate-key exception identified in the prior receipt. Truncated snapshots bypass parsing.

Reject excessive timestamps in `TryMap` and set `AllowDuplicateProperties = false` at all three snapshot parse sites. Batch buffering is unnecessary for the timestamp fix because the endpoint already skips rejected spans. Add a mixed-batch ingest test and duplicate-key tree and diff tests.


Status: complete
