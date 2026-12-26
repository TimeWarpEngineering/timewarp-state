# RR-delivery-07 by gpt-6.3-astra (reviewer-codex)

RR-delivery-07 Revise

**Corrected claim.** Opportunity. `verify-samples` can return success without checking its required packaged consumer or trimmed-publish target.

`verify-samples-command.cs:53–72` logs missing sample directories or projects. Lines 99–103 report success with zero packaged projects. Lines 156–159 silently skip a missing persistence project. Ordinary renamed samples remain recursively discoverable. Moving the packaged consumer changes its classification but leaves its package references intact, so its ordinary build can also fail.

A successful verification can produce a passing CI note when the remaining pipeline requirements succeed. `ci-command.cs:101–105` separately rejects missing package output, and `timewarp-state.slnx:25` can expose a missing persistence project earlier.

Return a nonzero exit for missing required inputs and add regression tests for each omission.


Status: complete
