# RR-clone-01 by gpt-6.3-astra (reviewer-codex)

RR-clone-01 Revise

**Corrected claim — Violation, constructed.** When no parameterless constructor exists, the planner can select a same-type copy constructor and pass null. Cloning throws if that constructor dereferences its argument.

`state-clone-planner.construction.cs:206-256,260-271` confirms two emission paths. An accessible copy constructor receives `new(default(T)!)`. An inaccessible record copy constructor selected as the fallback receives `New_…(default(T)!)`. An empty record or a null-tolerant constructor counters the unconditional failure claim.

`state-transaction-behavior.cs:81-112` places cloning before the exception handler, so affected dispatches fail without that handler publishing `ExceptionNotification`. The cited `EntraTenantLookupResult` demonstrates the constructor shape, but no state consumer establishes a produced trigger.

Exclude single-parameter same-type constructors from the candidates. Add runtime coverage for both accessible and inaccessible copy constructors, including a record with instance fields.


Status: complete
