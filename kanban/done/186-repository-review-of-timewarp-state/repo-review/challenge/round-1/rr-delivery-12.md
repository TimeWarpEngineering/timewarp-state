# RR-delivery-12 by grok-4.7 (reviewer-grok)

RR-delivery-12 Revise
`PushPackageRefAsync` (`tools/dev-cli/endpoints/ci-command.cs:170-219`) hashes each `*.nupkg`, builds a parentless commit, and force-pushes `refs/ci-packages/<tree>`. The same tree replaces that one ref. A new tree adds a ref. `scripts/ci-fast-path-gate.ps1:110-111` fetches only the ref for the tree under test. No deletion of `refs/ci-packages/` exists in this repo or in timewarp-ganda's source and documentation. `git ls-remote origin refs/ci-packages/*` returns 27 refs. A default clone does not fetch that namespace. Assemblies carry commit metadata, so each tree's nupkgs are mostly distinct blobs, and 27 times one tree's nupkg size is a fair estimate of reachable bytes, not a measured remote size. Task 150's RFC resolution 3 already records that blobs remain on the server after a later delete.
Corrected claim: Opportunity. Give `refs/ci-packages/*` a retention window and delete refs older than the fast path still needs. Deleting only the ref whose master run has uploaded `Packages-*` leaves the other trees. Deleting a ref does not itself shrink the object store.


Status: complete
