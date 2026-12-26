# RR-plus-17 by gpt-6.3-astra (reviewer-codex)

RR-plus-17 Revise

**Corrected claim.** Opportunity. Remove demonstrably redundant code and migrate dependent tests before deleting their helpers. Separate feature retirement from dead-code cleanup.

- Preserve `download-file.js`. Architecture and Dev Tools App both import it in `web.spa.lib.module.ts:28`, and packaging tests require it.
- Preserve the feature-flag absence regression test. Theme has active test-app consumers. Timers also have test dependencies.
- The notifier has consumers in `Routes.razor:10`, `route-render-tests.cs:31`, and `component-trim-roots.cs:25`. Coordinate removal with routing changes.
- `route-state.cs:57-65` reverses the supplied stack. Replace test setup with real actions. Preserve the exact-depth and single-entry regressions before deleting `go-back-repro-tests.cs`. The oversize test at `go-back-navigation-commit-tests.cs:227-232` alone does not cover those boundaries.
- The unused cache interface, unread private assembly attribute property, Fixie template examples, and duplicate `GeneratePackageOnBuild` setting are supported cleanup candidates.

ORACLE_RESULT: Done

Status: complete
