# RR-delivery-08 by gpt-6.3-astra (reviewer-codex)

RR-delivery-08 Revise

**Corrected claim.** Opportunity. The master push filter omits build inputs that the release guard treats as shipping changes, leaving affected commits without automatic promotion artifacts.

`workflow.yml:17–36` excludes `.editorconfig`, `BannedSymbols.txt`, `.config/**`, and `.tools/**`. The first-parent diff of `6ec25a6e` contains only `.editorconfig`, confirming the historical trigger. `artifact-source-walk.cs:62–80` stops at a shipping change without a qualifying run.

The release diagnostic at `release-pipeline.cs:226` conditionally recommends rerunning failed CI but omits the recovery for an absent run. Manual merge-mode dispatch is supported by `workflow.yml:154–166` and `artifact-source-walk-tests.cs:69–85`.

Add the omitted build inputs to the push filter and test their coverage. Preserve the explicit documentation-only exclusion. Replacing the filter with `paths-ignore: kanban/**` would broaden artifact production beyond that intent.

ORACLE_RESULT: Done

Status: complete
