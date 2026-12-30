# Can TimeWarp.State drive NetWasm.UI?

**Go for a limited adapter pilot.** Keep the store and generated dispatch. Publish property signals after the transaction settles. A failed async save restored the exact prior instance and refreshed neither binding. The first work is startup and packaging. A consumer cannot install today's packages or rely on the default service registration.

## Reproduce

From the repository root run `./samples/netwasm/run.sh` and open http://127.0.0.1:8188/.
See the [sample instructions](../../../../samples/netwasm/readme.md) for prerequisites and the two comparison modes.
Tested in Playwright Chromium with SDK 11.0.101, [NwUi.Browser 0.23.0](https://github.com/matengo/NetWasm.UI/tree/v0.23.0) and NetWasm.Sdk 0.17.1. This uses a patch above the UI release's 0.17.0 pin.
The app compiles the core and [Mediator contracts](https://github.com/TimeWarpEngineering/timewarp-mediator/tree/291f2ebbcb366bf243ab95635891ababd85f357c/source/timewarp-mediator) together, with State's local generator and TimeWarp.Mediator.Generators 15.0.0-beta.13. No package was published. A separate adapter package remains the goal. The combined build lets the experiment reach internal Store and generated chain constructors without changing the public API.

## Build boundary

- State inherits `net11.0` from `Directory.Build.props`. Mediator's `source/timewarp-mediator/timewarp-mediator.csproj` sets it directly. Neither provides a compatible asset for `net10.0-netwasm`. The source build needed no language rewrites with the .NET 11 compiler. This does not establish compatibility with a .NET 10 compiler. Keep the Roslyn generators on the build host.
- On the older target, use explicit logging and DI abstractions for State's `global-usings.cs`. Logging.Abstractions 10.0.0 brings both. Bypassing repository props also lost the annotations namespace (CS0234). The sample supplies the unused namespace locally. A real build should keep the build-time annotation dependency.
- NetWasm's immutable collection surface lacks `ImmutableInterlocked.Update` (CS0103 in `features/cloning/state-clone-registry.cs` and `extensions/state-registration-registry.cs`). The sample assigns the immutable replacement directly during single-threaded startup. Use a lock or a generated frozen table for a supported port. Preserve the existing concurrent implementation elsewhere.
- No additional contract source errors in Mediator. The linked build is evidence for these code paths only. Separate assemblies, package restore, analyzer delivery and multiple scopes still need a consumer test.

## Runtime evidence

Run the diagnostics mode for the first five rows. Paths below are under `source/timewarp-state` unless qualified.

| Operation and file | Chromium result or source evidence | Port |
|---|---|---|
| Default `AddTimeWarpState`, `extensions/service-collection-extensions.add-timewarp-state.cs` | `Assembly.GetCallingAssembly()` threw PlatformNotSupportedException | Emit an explicit registration entry point. |
| Explicit assemblies, `extensions/state-registration-registry.cs` | `RunModuleConstructor(assembly.ManifestModule.ModuleHandle)` threw ArgumentException for an uninitialized handle | Call generated registration directly. Explicit assemblies alone do not fix startup. |
| `extensions/service-collection-extensions.add-action-catalog.cs` | Dynamic assembly attribute lookup threw PlatformNotSupportedException, compiler warning NW1019 | Pass generated catalog entries directly. |
| `features/state-manifest/state-manifest.cs` | Same exception and NW1019 in FromAssembly | Use generated JSON with Parse or export at build time. |
| Mediator `source/timewarp-mediator-generators/mediator-emitter.registration.cs` → `MediatorServiceCollectionExtensions.g.cs` | Adding services succeeded. Resolving the generated sender through stock Microsoft DI threw PlatformNotSupportedException on member lookup. | Emit factories for sender, publisher, chains, handlers and closed behaviors. State's Store, Subscriptions, open logger and generated `TryAddTransient<T>` in `source/timewarp-state-source-generator/state-clone-planner.emit.cs` share this risk. Test the [NetWasm DI alternative](https://github.com/matengo/NetWasm.UI/blob/v0.23.0/docs/libraries.md) separately. A generator cannot assume it sees another generator's registrations. |
| Runtime type names in `features/pipeline/exception-notification.cs` and `features/state-manifest/state-manifest.cs` | The published runtime falls back to `type#<id>` when a display name is missing. The measured builds disable type names. Diagnostics enables them. This fallback cannot supply the full name used by `ExceptionNotification.RequestName` or the manifest's simple name. The browser probe did not assert name equality. | Enable type names and verify both formats, or generate stable constants for each state and action. |
| `extensions/type-extensions.cs` and `features/state-initialization/state-initialization-pre-processor.cs` | Nested action discovery via DeclaringType and IsAssignableFrom worked. The generated chain resolved initialization before transaction. | Retain this path and test across assemblies. |
| `TimeWarpStateClones.g.cs` from `state-clone-planner.emit.cs`, `features/cloning/clone-map.cs` | Module initialization registered the clone. Generated field accessors copied both integers. | No manual clone. Extend coverage to graphs and cycles. |
| `Sender_ClientPipeline.g.cs`, `Publisher_ClientPipeline.g.cs`, `store/store.cs`, `features/pipeline/state-transaction-behavior.cs` | Typed dispatch, both behaviors, GUID checks, async continuation and rollback worked with the sample's explicit provider. Publisher had no listeners. | Keep generated dispatch. Test notification handlers, cancellation and overlapping actions separately. |

The generated chain is visible under `samples/netwasm/obj/Release/net10.0-netwasm/generated`. The sample registers closed services in `bridge.cs`, bypassing reflection activation. It enables rethrow so a rejected save must reach the catch after rollback. Successful dispatch checks a different GUID and the previous reference. Save waits 20 ms, increments the second field and optionally throws. The rollback check requires reference identity. The two panel values also check that prior data survived cloning.

## Which bindings update?

`program.cs` renders two component types twice. Each reactive text callback counts its own evaluations. These are binding reads, not component builds or a count of DOM mutations. Both strategies read the same settled store in one scheduler batch.

| After | Values left/right | State signal reads left/right | Property signal reads left/right |
|---|---|---|---|
| Mount | 0/0 | 1/1 | 1/1 |
| Increment | 1/0 | 2/2 | 2/1 |
| Save async | 1/1 | 3/3 | 2/2 |
| Reject save | 1/1 | 3/3 | 2/2 |

[Final browser view](../evidence/index.png). A new state reference wakes both readers. Integer equality filters unchanged properties. Store.Commit installs the clone **before** mutation, so subscribing there would expose stale or rejected data. A package should wrap the transaction with an outer behavior, reconcile the live state on completion including failure, and dispose bindings with the UI scope. The sample serializes clicks and only observes sends made through its UI.

## Download cost

Release, loopback Python HTTP server without compression, fresh origins, same HTML and signals, type names disabled in both measured builds. After all three clicks sum `encodedBodySize` from navigation and resource timing in Chromium. Include requested JS, JSON and the small symbols file, exclude headers, build artifacts and the separate diagnostics mode.

| Build | Wasm bytes | All 16 response bodies, bytes |
|---|---:|---:|
| Baseline, manual copy | 133,913 | 382,063 |
| State + Mediator + bridge | 398,784 | 652,682 |
| Added | 264,871 | 270,619 |

The increase is about 71% for this small app. It includes the supporting libraries and pipeline checks. Treat the 270,619-byte increase as a lower bound for this probe when runtime names are required. Measure Brotli on a representative app before making a size commitment.

Repeating both Release publishes with `-p:NetWasmTypeNames=true` and diagnostics off left the baseline module at 133,913 bytes and grew the State module to 414,173 bytes (+15,389). The difference between modules rose to 280,260 bytes. Supporting files also changed, so this comparison covers only `browser/Probe.wasm`. The table above remains the browser measurement with names disabled.

```js
[...performance.getEntriesByType("navigation"), ...performance.getEntriesByType("resource")]
  .reduce((bytes, entry) => bytes + entry.encodedBodySize, 0)
```

## Optional features

Source assessment only. “Works” here means the feature stays on its existing host. No optional package ran in the browser.

| Feature | Verdict | Reason and source under source/ |
|---|---|---|
| Plus basic navigation | Not needed | NetWasm.UI has a router. Omit the Blazor NavigationManager bridge. |
| Plus history, back, breadcrumbs and title | Needs a port | `timewarp-state-plus/features/routing` and Razor components depend on location events and JS interop. Rebind custom history policy only if needed. |
| Plus theme | Needs a port | Move plain `features/theme` state and update action out of the Razor package, bind a theme signal. |
| Plus action tracking | Needs a port | Replace IsDefined in `features/action-tracking/pipeline/active-action-behavior.cs` with generated flags. Reuse start/complete actions. |
| Plus persistence and cache keys | Needs a port | Preserve the `Type.FullName` keys in `features/persistence/persistent-state-storage-key.cs` and the action prefix in `state/timewarp-cacheable-state.cs` across builds. Replace Blazored storage, attribute lookup and runtime serialization in `features/persistence` and `state/timewarp-cacheable-state.cs` with browser storage, static policy and generated JSON. |
| Plus timers, activity reset and elapsed notifications | Needs a port | Validate scheduling and disposal in `features/timers/timer-state/timer-state.cs`. Adapt Timer and synchronization context, preserve the postprocessor. |
| Plus assembly metadata and registration | Needs a port | Replace reflection in `extensions/assembly-extensions.cs` and wire factories in `extensions/service-collection-extensions.cs`. |
| Telemetry action spans, errors, cancellation, initialization and snapshot cache | Needs a port | Retarget `timewarp-state-telemetry`. Keep `timewarp.state.state_type` equal to the manifest’s `Type.Name` and use the matching action name. Validate ActivitySource/listener in `telemetry-behavior.cs`, JSON metadata and GUID exclusion in `state-snapshot-recorder.cs`, and factory registration. |
| Blazor render and circuit spans | Not needed | No Blazor renderer or server circuit. Instrument signal effects separately if needed. |
| DevTools inspector, action log, state tree, diff, server batching, discovery and OTLP export | Works | Existing external viewer and `timewarp-state-devtools-export` stay on the server with the same span schema. |
| DevTools browser capture and upload | Needs a port | Replace Blazor bootstrap and terminal logging, verify ActivityListener, Channel, Delay, HTTP and CORS in `timewarp-state-devtools-wasm/dev-tools-wasm-exporter.cs`. Preserve generated JSON and /ingest/spans. |
| DevTools manifest | Needs a port | Join spans to manifest entries using stable state and action names. Numeric type IDs cannot identify them across builds. For static hosting send generated JSON to /ingest/manifest at build/deploy time instead of assembly discovery in `dev-tools-manifest-publisher.cs`. |

## Follow-up cards in order

Estimates are engineering days for one developer, including focused tests. Optional work can wait for demand.

1. **timewarp-mediator, 2–4 days.** Add a net10.0 contracts asset alongside net11.0. Verify the matching analyzer and generator on the intended compiler host and a packaged consumer.
2. **timewarp-mediator, 4–7 days.** Generate closed activation factories, preserve service lifetimes and verify scoped send/publish across assemblies. Internal chain names are unstable.
3. **timewarp-state, 4–7 days.** Add the compatible core asset, explicit abstractions, portable registry updates and generated startup, catalog and manifest access. Generate simple and full name constants for exceptions, persistence, spans and DevTools from the same symbols as the manifest. Prove packaged clone registration without module forcing.
4. **timewarp-state, 4–6 days.** Build a separate timewarp-state-netwasm adapter with per-property selectors, scope disposal, rollback, cancellation and concurrent dispatch tests. Keep NetWasm dependencies out of core. Pin and retest each UI/SDK upgrade while APIs are 0.x.
5. **timewarp-state, 2–4 days.** Add a licensed browser CI lane and compare compressed downloads against a real consumer. Stop before release if cost or licensing is unacceptable.
6. **Optional timewarp-state cards.** Split Plus features and port storage and timers (8–15 days). Validate diagnostics and port the browser exporter (6–10 days). File upstream NetWasm reproductions for missing APIs if needed. No UI framework fork is required by this experiment.

## License boundary

[NetWasm.UI is MIT](https://github.com/matengo/NetWasm.UI/blob/v0.23.0/LICENSE). The [SDK 0.17.1 bundled license](https://www.nuget.org/packages/NetWasm.Sdk/0.17.1/License) is NetWasm Community License 1.0, source-available. It covers compiler, linker, optimizer and developer tools. Separately MIT-licensed CoreLib/runtime files and generated app output have different terms. Ordinary free internal organizational use requires a non-government organization with **fewer than 250 employees and less than USD 10 million annual revenue**, counting affiliates. Sections 4–5 separately cover qualifying open-source work, personal and educational use, limited internal evaluation (30 consecutive days), contractors and commercial grants. Public source alone does not establish eligibility. Consumers and CI operators outside a permitted use need appropriate commercial rights. Do not bundle the toolchain with the adapter.
