# RR-generator-08 by grok-4.7 (reviewer-grok)

RR-generator-08 Revise
The class/record split is real, and the title's remedy is wider than that split. `WasServedBefore` (`action-set-shape.cs:101-102`) is a non-record class action in a non-record class state. `GetMethod` (`action-fact-extractor.cs:85`) then drops TWSG003 for every other shape, which is why `Should_Skip_Silently_Shapes_Not_Served_Before` expects an empty diagnostic list. Records are a current shape: `timewarp-ganda`'s intake plugin uses `sealed record Action` inside `partial class IntakeUiState`. Those actions are public, on a partial state, with public parameter types, so generation succeeds and they do not depend on the silence. `ApplicationState.FiveSecondTask` is a record action with `Task FiveSecondTask(CancellationToken? externalCancellationToken = null)`, so it is a user method either under the identical-signature rule or under "any method with this name".

"Any method with that name wins" is not the current class rule. For a served-before action, only an identical parameter list sets `MethodDeclaredByUser` (`action-set-shape.cs:89-91`, Design lines 36-37). A class action with a different signature still gets the generated method. Collapsing to the record rule would stop emitting that overload. `[PersistentState]` is also not a pre-142 leftover sitting beside current discovery. `IsPersistentStateName` (`persistence-fact-extractor.cs:43-48`) and `GetMethod` (`:111`, class name only) are how every current attribute is found. The only such attribute in the State, Ganda, and Architecture trees searched is `TimeWarp.Features.Persistence.PersistentStateAttribute`.

Corrected claim: Opportunity. Report TWSG003 for every shape whose method cannot be generated, and bind `[PersistentState]` to `TimeWarp.Features.Persistence.PersistentStateAttribute`. Leave the class rule that only an identical parameter list suppresses generation. `FiveSecondTask` still builds. The silent-failure tests become TWSG003.


Status: complete
