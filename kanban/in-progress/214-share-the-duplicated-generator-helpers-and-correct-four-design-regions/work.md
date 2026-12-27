## Goal (implementer restatement)

Share the duplicated generator helpers and correct four Design regions
- **RR-generator-06:** State's copy of Mediator's request-pattern reader has fallen behind.
- **RR-generator-09:** Design regions record a rerun limit that Roslyn does not have.
- **RR-generator-11:** One owner for the action-set placement rule and for the partial type header.
- One helper each for removing the `ActionSet` suffix, `IsPartial`, the state interface name and the partial type header. Each placement check keeps its own limits.
- Use Mediator's request reader and delete the copy. If Mediator does not expose it, port its accessible-candidate lookup.
- Correct the four Design regions about reruns, and carry clone diagnostics as plain data.
- **Final wording:** State's copy of Mediator's reader lacks the fallback for a name that an inaccessible type duplicates. The response can be missing from the manifest. Handler names are not affected. Fix: Port the accessible-candidate lookup, or use Mediator's reader and delete the copy.
- **Final wording:** Roslyn 5.12.0 reruns the transform for unchanged trees, so four Design regions are wrong. The fix also stores plain diagnostic data in the graph instead of `Diagnostic`.
- **Fix:** correct the four regions. Carry clone diagnostics as `GeneratorDiagnosticInfo`, like the other facts, which makes the Purpose true.
- **Final wording:** The three placement checks accept different shapes on purpose, so one shared rule would be wrong. Only helpers are duplicated, and one removes every `ActionSet` in a name instead of the suffix. Fix: Share the suffix removal, `IsPartial`, the state interface name and the partial header. Leave each check's own limits.
- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

2026-12-27, implementer for task 214.

Mediator's RequestPatternReader is internal to the analyzer. Ported its metadata lookup fallback after checking the current reader. The persistence scan also uses the suffix helper because it considers every nested type.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:07:07Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 11c154b1-b6eb-40fb-9e3d-92a6a1c01013, max-turns 120, artifacts verdict.json — 2026-12-27T09:09:07Z

## Results

State now resolves a duplicated request interface when exactly one candidate is accessible, preserving the manifest response. Dispatch and catalog names retain embedded ActionSet text. Source actions, declared actions and reducers share partial type headers while keeping their own placement checks. Clone failures travel through the graph as equatable data and report against the current syntax tree. Four Design regions now describe Roslyn 5.12.0 reruns on unchanged trees.

### How to validate

- `./bin/dev build` passed with zero warnings and errors after correcting the clone list type and header variable names.
- Smoke with `dotnet vstest tests/timewarp-state-source-generator-tests/bin/Release/net11.0/timewarp-state-source-generator-tests.dll --Tests:Given_ActionSet_Inside_The_Method_Name,Given_Duplicate_Interface_Names_Only_One_Accessible_Candidate_Resolves,Given_An_Equivalent_Tree_The_Clone_Error_Uses_The_Current_Tree`. All three passed. These Fixie files lack the `#if !JARIBU_MULTI` guard and CI runs the full files.
- `action-set-method-generator-tests.cs` regression passed. Expect EditActionSetName as the method and Counter.EditActionSetName in the catalog.
- `declared-action-generator-tests.cs` regression passed. Expect string for one visible interface and no response for two visible interfaces.
- `generator-incrementality-tests.cs` regression passed. Expect an unchanged clone plan and TWSG002 on the replacement tree.
- `ganda repo audit --fix` passed with 45 checks passed, zero failures and four warnings.

### Review disposition

- Rounds: 1. Effort 2, roster `general`. Reviewed commit 32c861735f783319a2c94621a6cbfcf539cb8d7d.
- Findings: bug 0, suggestion 0, nit 0. Open 0.
- Disposition: clean.
- Records: `review/review-framework.md`, `review/round-1/merged.md`.

## Review

- Round 1: Done
