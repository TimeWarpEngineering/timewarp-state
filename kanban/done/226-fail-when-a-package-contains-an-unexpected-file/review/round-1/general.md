# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bb26072718efe52abba33d0616bce2b16f9b36e2..f28c9410c56cebca12513be5c4d49a555f475e83
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the full product diff (nupkg-content-tests.cs and the new package-files.cs), the pack command that runs these tests, the CI workflow, and the recorded results in work.md.

Correctness: the allowed list is scoped per package and compared with ordinal matching. I listed the entries of all seven packages in artifacts/packages and each one is allowed. The core-properties file name nuget.psmdcp is a fixed string in the installed SDK 11.0.101, and the three beta.26 packages I listed from nuget.org (State, Blazor and Plus) use the same name. The latest master CI run also used SDK 11.0.101. The fingerprint pattern fixes the prefix, the suffix, a length of ten and the lowercase alphanumeric characters, and it matches the real Blazor module and Plus CSS bundle names.

No check was weakened: the removed Blazor bans on contentFiles and .ts files are covered by the allowed list, which is stricter. The required DLL and analyzer checks moved to PackageFiles, and the static web asset and source map checks remain. An unknown package id still fails.

Tests: the new fixture proves that an extra file fails with the package id and path in the message. The fingerprint fixture covers the wrong package and a nested path. FailPlusWhenDownloadFileIsMissing still fails for its intended reason, because every entry in that fixture is allowed. The parser fixtures are kept.

Recorded gates cover the change, and the six tests reported match the six in the file. Conclusion: no findings.
