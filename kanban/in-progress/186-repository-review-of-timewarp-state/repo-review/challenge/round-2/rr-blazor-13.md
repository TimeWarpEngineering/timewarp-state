# RR-blazor-13 by gpt-6.3-astra (reviewer-codex)

RR-blazor-13 Revise

Opportunity. Narrow the deletion list to demonstrated obsolete or redundant code and account for existing consumers.

Copic directly calls `RegisterRenderTriggerCondition<ActionTrackingState>` in `LossRunTable.razor:21`, `PolicyTable.razor:21`, and `AccountUsersTable.razor:18`. Its `App.razor:23` calls `ShouldReRender<ApplicationState>`. Both protected methods have real consumers. Retain them unless those consumers are migrated.

The obsolete subscription registration surface can be retired with its context, registration, cleanup, and affected tests while preserving `[SuppressRender]`. The JSON request templates have no demonstrated active consumer. Move `RenderModeDisplay` and its trim root into the test application, which constructs the component in `base-component.cs:22–25`.

The empty serialization constructor drops its arguments. Both public dispatch-builder overloads enforce `IAction` at `javascript-dispatch-builder.cs:25–40`, supporting removal of the redundant handler check under the current registration paths. The disposal catch can be removed independently of the initialization catch. `DisposeAsync()` has an explicit consumer in `json-request-handler-tests.cs:56`, so deleting that surface also requires addressing the test and intended disposal contract.

The unused imports and repeated IL warning lists are reasonable cleanup candidates. `Directory.Build.props:30` establishes the general warnings-as-errors policy. Confirm equivalent compiler and publish behavior before deleting the explicit lists. No build or audit was run during this read-only challenge.

ORACLE_RESULT: Done

Status: complete
