# RR-generator-08 by gpt-6.3-astra (reviewer-codex)

RR-generator-08 Revise

`action-set-shape.cs:83–102` and `action-fact-extractor.cs:75–95` confirm that generation failures produce different diagnostics depending on `ServedBefore`. The silent-failure tests explicitly exercise this distinction.

The proposed universal name-only suppression would also remove generated overloads for plain class actions when an unrelated user method shares their name. `ApplicationState.FiveSecondTask` has matching parameters and does not establish that this broader suppression is safe. Persistence discovery at `persistence-fact-extractor.cs:35–48,109–111` matches spelling and short attribute names.

**Corrected claim:** Opportunity. Report TWSG003 consistently for recognized action sets with generation failures. Preserve generation of distinct class overloads and existing user-method handling. Bind persistence discovery to `TimeWarp.Features.Persistence.PersistentStateAttribute`. Update the silent-failure tests and add coverage for unrelated attributes and same-name overloads.


Status: complete
