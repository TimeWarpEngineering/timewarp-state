# RR-generator-07 by grok-4.7 (reviewer-grok)

RR-generator-07 Uphold
A correctly placed `[CatalogAction]` is omitted with no diagnostic in both cases. `GetCatalogEntry` returns null when `Failure` is set (`action-fact-extractor.cs:163`) and when a hand-written method is not callable by the executor (`:164`). `GetMethod` emits TWSG003 only when `ServedBefore` is true (`:85`). `WasServedBefore` (`action-set-shape.cs:101-102`) is a non-record class action in a non-record class state, so a record or struct failure is silent. `CatalogActionAnalyzer` (`catalog-action-analyzer.cs:7-8`) reports a misplaced attribute as TWS0004. These two actions pass that placement check. `Given_Record_Action_With_A_Method_Of_Another_Signature_Skips_The_Entry` compiles and asserts no catalog file. The executor calls `state.Method(..., externalCancellationToken: ct)`, so the attribute the user wrote never becomes a catalog entry and nothing says why. Reporting that reason on the attribute, as `ReducerFacts` does for TWS0014, is the small fix. The existing test is the recurrence.


Status: complete
