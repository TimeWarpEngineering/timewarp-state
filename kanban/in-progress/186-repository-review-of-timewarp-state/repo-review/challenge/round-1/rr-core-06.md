# RR-core-06 by grok-4.7 (reviewer-grok)

RR-core-06 Uphold
On every non-cancellation handler exception the notification is built with `nameof(StateTransactionBehavior<TRequest, TResponse>)` (`state-transaction-behavior.cs` 153–159). `nameof` on that constructed generic is the string `StateTransactionBehavior`, with no request type. `ExceptionNotification`’s Purpose says it carries the name of the request whose handler threw (`exception-notification.cs` 2–3), and the constructor parameter is `requestName`. The warning logged just above records `enclosingStateType`, which is the state, and that value is not copied onto the notification. `ThrowExceptionPage` sends an action that throws, so the trigger is produced. Subscribers that read only `Exception` do not make the published name correct. Replacing the string with `typeof(TRequest)` matches the type’s job and removes the slot that can hold the behavior name.


Status: complete
