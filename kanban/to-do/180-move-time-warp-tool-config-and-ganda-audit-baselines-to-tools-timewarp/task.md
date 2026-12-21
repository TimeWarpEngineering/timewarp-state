# Move TimeWarp tool config and Ganda audit baselines to .tools/timewarp

## Description

Move TimeWarp tool config and Ganda audit baselines to .tools/timewarp

Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2.

Spec: `documentation/developer/reference/tools-timewarp-path-migration.md` in TimeWarpEngineering/timewarp-flow, git blob `cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`. Read that exact blob: `git -C <timewarp-flow origin-home> cat-file -p cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`, or `gh api -H 'Accept: application/vnd.github.raw+json' repos/TimeWarpEngineering/timewarp-flow/git/blobs/cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`. When neither returns it, end Blocked and name the blob.

Follow its Procedure in the claimed worktree: save the procedure script it pins by git blob (`tools-timewarp-path-migration.sh`) to a file outside the checkout, run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the edits its Allowed updates table permits, one commit, then post-checks Q1 to Q9 on it. Record Q10 (host) and Q11 (after merge) by kind.

- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a `paths-ignore` filter that `ttp triggers` stops on, a failed pre-check, or a stopping match under Allowed updates, change nothing and end Blocked, naming each path.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write a `### Migration evidence` section: the plan lines, then one line per check id with its kind (ran, source review, host, after merge) and its result.

- Repo change spec tools-timewarp-paths sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161
- Applicability when minted: needs the change: not (.timewarp/dev.jsonc is missing) at b49b4806157c (origin/HEAD)

Done when every condition below holds on the merged default branch:

- .timewarp/dev.jsonc is missing
- .timewarp/ganda.jsonc is missing
- .timewarp/suppression-baseline.json is missing
- .timewarp/line-cap-baseline.json is missing
- .timewarp/source-comments-baseline.json is missing
- .timewarp/region-annotations-baseline.json is missing

Recheck first: in the claimed worktree, test those conditions again before changing anything. When they all hold already, change no product file and write `No product change: already current under repo change spec tools-timewarp-paths` under ## Results.

Release: none. This wave publishes no package: do not bump <Version> for this change, cut a release, or wait for a feed. The task walk's audit still runs; when it bumps a version that was already released (its released-version fix), commit that bump with this change. That bump is not a publish.

## Session

- Minted by ganda task wave run 20261221T084151Z-3bfd38
- Wave plan: no release
