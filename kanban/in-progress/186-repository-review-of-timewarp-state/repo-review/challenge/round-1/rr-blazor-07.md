# RR-blazor-07 by grok-4.7 (reviewer-grok)

RR-blazor-07 Uphold
`TimeWarpStateInputComponent<TValue>` builds `Id` from `GetType().Name` plus a count keyed by `TValue` (`timewarp-state-input-component.cs:19-25,60-67`). For `CustomInput<int>` and `CustomInput<string>`, `Type.Name` is `CustomInput`1` for both and each closed form has its own count, so the first of each is `CustomInput`1-1`. `Subscriptions.TryAdd` is per state type and component id (`subscriptions.cs:150-153`), and `RemoveAllForComponent` deletes every state type for that id (`subscriptions.cs:165-179`). `CustomInput.razor:10` uses that string as the DOM `id`, and `GetThemeClass` reads `ThemeState`, which calls `GetState<ThemeState>()` (`base-input-component.cs:19`). The second input’s theme subscription is dropped, and disposing either input removes the shared entry. Two instances of one closed form do not collide, because that form’s count still advances. Counting by name, as `TimeWarpStateComponent` does at `timewarp-state-component.cs:45-47`, separates the closed forms. The test page only mounts `CustomInput<int>`, so the two-form trigger stays constructed.


Status: complete
