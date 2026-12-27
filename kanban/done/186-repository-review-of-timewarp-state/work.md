# Work: repository review of timewarp-state

## Notes

- Review state: `repo-review/state.md`. Synthesis: `repo-review/synthesis.md`. Inventory: `repo-review/inventory.md`. Diagrams: `repo-review/architecture.md`. Verdicts: `repo-review/disposition.md`. Proposed tasks and owner questions: `repo-review/recommendations.md`. Proposed diagram: `repo-review/proposed-architecture.md`.

## Session

- 2026-12-23 inventory unit: claude-opus-5-6 / 17c5f07c-a1c2-4745-bdb2-409becdcccc4
- 2026-12-23 boundary `core` unit: claude-opus-5-6 / 6431216a-9f83-455d-831f-62844c1f1ea2
- 2026-12-23 boundary `clone` unit: claude-opus-5-6 / 1fd5ec2b-4034-4880-a757-be10fc660b0e
- 2026-12-23 boundary `generator` unit: claude-opus-5-6 / bc0b4a3f-a92b-4ecf-8207-10a387463749
- 2026-12-23 boundary `blazor` unit: claude-opus-5-6 / 132c393c-7814-4546-aad6-5c9a61a3f9ba
- 2026-12-23 boundary `plus` unit: claude-opus-5-6 / 6439daa1-62c0-4395-94aa-4298505c882c
- 2026-12-23 boundary `channel` unit: claude-opus-5-6 / 02f1808f-7437-426a-9204-8a77bc92c5d8
- 2026-12-23 boundary `inspector` unit: claude-opus-5-6 / 07acfb7d-e974-49dd-976f-be793c206729
- 2026-12-23 boundary `delivery` unit: claude-opus-5-6 / 6876e26e-714d-4214-b819-b898decfd265
- 2026-12-23 boundary `consumers` unit: claude-opus-5-6 / 874c638a-d693-4104-870c-17b7bde946dd
- 2026-12-23 synthesis unit: claude-opus-5-6 / 346195c3-27b9-49da-86c5-254ad8a1accc
- 2026-12-27 disposition unit: claude-opus-5-6 / ff623833-dbe4-4a33-88e4-3a51c92d8e81
- 2026-12-27 recommendations unit: claude-opus-5-6 / fd774a28-adcf-4f9f-84c5-42af7e5bbb94

## Owner questions

### Owner question

| Q1. Should the timers feature be deleted from Plus? It is documented, but no org app uses it, and backlog task 110 lists it as unused | T32, T33 | Yes | T32 fixes two timer faults instead, and T33 also corrects the timers readme |

Answer: No. The timers feature stays, and its two faults are fixed. (Steven, 2026-12-27. It replaces the suggested answer taken on 2026-12-26)

### Owner question

| Q2. Should the Policies package be retired, once its useful rules are analyzers and Copic no longer uses it? | T34, T35, T36 | Yes | Drop T34. T35 fixes the two wrong policies instead. T36 leaves the persistence types in core |

Answer: Yes. The Policies package is retired, once its useful rules are analyzers and Copic no longer uses it. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q3. Should CI collect code coverage from the unit suites, or should coverage collection be deleted? | T38 | Collect it | T38 deletes the collector, the upload step and the report, and records an audit exception |

Answer: CI collects code coverage from the unit suites. (suggested answer, taken on Steven's request of 2026-12-26)

### Owner question

| Q4. Is a documentation site build with `docfx` coming back? | T42 | No, so delete the tool | T42 moves `docfx` to a tool manifest in `documentation/` |

Answer: No. The `docfx` tool is deleted. (suggested answer, taken on Steven's request of 2026-12-26)

## Blocked

waiting on Steven: decisions recorded, ready to close
