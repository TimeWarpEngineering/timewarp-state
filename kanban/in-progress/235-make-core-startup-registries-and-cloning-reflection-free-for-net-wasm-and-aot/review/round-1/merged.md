# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e06b9cc6314bbaa07c32a305efa0e4fea692550c..52ac54d17c5dabfd91e2d3e1411db7f2b27f352a
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/topics/cloning.md:24

Opportunity (documentation drift). The new public entry points AddGeneratedTimeWarpState and AddGeneratedActionCatalog, and the generated GeneratedStateRegistration.Register, are described only in samples/netwasm/readme.md. cloning.md:24 still says the registrar calls TryAddTransient<T>() for each concrete state, but the generator now emits TryAddTransient<T> with a closed factory. action-catalog.md:69 describes only the assembly attribute path. Trigger (produced): a NetWasm or NativeAOT host author reads the topic pages and finds only the assembly-based calls, which use the reflection this task set out to avoid. Impact: the reflection-free path is not discoverable, and the dependency injection section is inaccurate. Fix: in the Dependency injection section of cloning.md, describe the closed factories, how a constructor is chosen when a state has several, and AddGeneratedTimeWarpState(<AssemblyNamespace>.GeneratedStateRegistration.Register) called once per assembly. State that TimeWarpStateOptions.Assemblies is not used on that path. In action-catalog.md, add AddGeneratedActionCatalog(<AssemblyNamespace>.GeneratedActionCatalog.All). Recurrence: none proposed; this is a judgment about prose.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-state/extensions/service-collection-extensions.add-timewarp-state.cs:2

Opportunity. Purpose and Design regions no longer match the code this change wrote. (1) service-collection-extensions.add-timewarp-state.cs:2 now reads 'registers the Store, Subscriptions, timeWarpStateOptions, and ...'. The word 'options' appears to have been caught by an identifier rename; restore 'options'. (2) state-registration-registry.cs:8 says the delegate calls TryAddTransient<T>() so the trimmer sees the closed type. It now calls TryAddTransient<T> with a factory that names the constructor directly. (3) state-clone-planner.emit.cs:14-15 says TryAddTransient<T> names the DI constructor. The emitted factory's new expression does that now. (4) service-collection-extensions.add-action-catalog.cs:6-7: the new first sentence is about AddGeneratedActionCatalog, so the next sentence, 'Reads each assembly's ActionCatalogProviderAttribute', appears to describe the wrong method; name AddActionCatalog as its subject. Trigger (produced): anyone reading these regions as statements of intent. Impact: the intent source contradicts the code. Fix: correct the four comments; no code change is needed. Recurrence: none proposed; this is a judgment about prose.

## Reviewer summary

I reviewed task 235 at 52ac54d1 (round 1, general axis). I found no correctness defects. Two findings are open: one suggestion and one nit, both about text the change left stale or missing.

The registry swaps, closed factories, generated registrar, catalog overload and logger fallbacks do what the task asks. The existing entry points keep their signatures. The implementer's goal restatement matches the task, so there is no misread to record.

- **M1:** the shipped documentation never mentions AddGeneratedTimeWarpState or AddGeneratedActionCatalog, and it still describes the old activation call.
- **M2:** several Purpose and Design regions are now wrong, including one apparent rename slip.

I ran no build, test, audit or hook, and no targeted command. The recorded results cover the Release build, targeted Fixie runs, a trimmed publish, the three NetWasm modes in Chromium, and the audit. The full ./bin/dev test run is not done; work.md leaves it to CI, and its checklist item is still unticked.

Two residual risks, neither raised as a finding:
- The NetWasm catalog check passes an empty list, so generated catalog entries have only been exercised on CoreCLR. The sample readme says so.
- Generated factories use a plain `new`, so a state with required members would no longer compile. A text search of the org's other checked-out repos found no state files with required members.

## Reviewer detail

fix pass needed for open findings M1, M2
