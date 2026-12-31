# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e06b9cc6314bbaa07c32a305efa0e4fea692550c..52ac54d17c5dabfd91e2d3e1411db7f2b27f352a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/topics/cloning.md:24

Opportunity (documentation drift). The new public entry points AddGeneratedTimeWarpState and AddGeneratedActionCatalog, and the generated GeneratedStateRegistration.Register, are described only in samples/netwasm/readme.md. cloning.md:24 still says the registrar calls TryAddTransient<T>() for each concrete state, but the generator now emits TryAddTransient<T> with a closed factory. action-catalog.md:69 describes only the assembly attribute path. Trigger (produced): a NetWasm or NativeAOT host author reads the topic pages and finds only the assembly-based calls, which use the reflection this task set out to avoid. Impact: the reflection-free path is not discoverable, and the dependency injection section is inaccurate. Fix: in the Dependency injection section of cloning.md, describe the closed factories, how a constructor is chosen when a state has several, and AddGeneratedTimeWarpState(<AssemblyNamespace>.GeneratedStateRegistration.Register) called once per assembly. State that TimeWarpStateOptions.Assemblies is not used on that path. In action-catalog.md, add AddGeneratedActionCatalog(<AssemblyNamespace>.GeneratedActionCatalog.All). Recurrence: none proposed; this is a judgment about prose.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-state/extensions/service-collection-extensions.add-timewarp-state.cs:2

Opportunity. Purpose and Design regions no longer match the code this change wrote. (1) service-collection-extensions.add-timewarp-state.cs:2 now reads 'registers the Store, Subscriptions, timeWarpStateOptions, and ...'. The word 'options' appears to have been caught by an identifier rename; restore 'options'. (2) state-registration-registry.cs:8 says the delegate calls TryAddTransient<T>() so the trimmer sees the closed type. It now calls TryAddTransient<T> with a factory that names the constructor directly. (3) state-clone-planner.emit.cs:14-15 says TryAddTransient<T> names the DI constructor. The emitted factory's new expression does that now. (4) service-collection-extensions.add-action-catalog.cs:6-7: the new first sentence is about AddGeneratedActionCatalog, so the next sentence, 'Reads each assembly's ActionCatalogProviderAttribute', appears to describe the wrong method; name AddActionCatalog as its subject. Trigger (produced): anyone reading these regions as statements of intent. Impact: the intent source contradicts the code. Fix: correct the four comments; no code change is needed. Recurrence: none proposed; this is a judgment about prose.

## Reviewer notes

I read the full diff of source, samples, tests and golden files, and the surrounding generator and runtime code.

Registries: both writers swap an immutable dictionary under a lock, and the fields are volatile, so lock-free readers see complete snapshots. Running the generated Register again after the module initializer is harmless because it uses SetItem.

Generated factories: constructors are tried from most to fewest parameters. When there are several, IServiceProviderIsService is checked before anything is resolved, so persistence constructors such as BlueState(Guid, int) fall through to the parameterless one. The display format omits nullable reference annotations, so the emitted typeof expressions are valid. Enum, null and struct defaults produce valid casts. AddServices is emitted alongside the generated registrar for nameable states.

Core startup: the Store and Subscriptions factories match their constructors, keep user-registered loggers and fall back to NullLogger. The legacy path keeps calling-assembly discovery, module constructor execution and the open generic logger fallback. The transaction behavior and the initialization pre-processor accept a missing logger without changing existing constructor signatures.

Tests and record: the new integration test covers two assemblies, an injected constructor, a state with overloaded constructors, the catalog and cloning. The golden changes follow from the deliberate generator output change. The recorded validation covers the change, except for the full test run that work.md leaves to CI.

Requirements: the restatement matches the task. The probe uses a ProjectReference, the ImmutableInterlocked shim is gone, and the diff adds no NetWasm or NwUi package reference to core.

Conclusion: no violations. M1 (missing and stale documentation) and M2 (stale Purpose and Design regions) are open.
