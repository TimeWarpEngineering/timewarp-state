# RR-clone-05 by grok-4.7 (reviewer-grok)

RR-clone-05 Uphold

`EnumerateFields` only yields fields from `GetMembers()` (`symbols.cs:111-123`). On Roslyn 5.12.0, the same version this repo pins, a field-like `public event Action? Changed` has a compiler-generated backing field that `GetMembers()` does not return, and the planner emits no diagnostic. The implementation-assembly scan skips any field whose name matches an event (`metadata.cs:65-71`), so those subscribers are dropped on purpose and without TWSG002. The Design text says implicit fields include field-like event backing fields and that they are copied, and it points at `EnumerateAutoProperties` for the metadata case (`symbols.cs:15-17`). That method yields only auto-properties (`symbols.cs:61-74`). After the clone is installed, the new object's event field is still at its constructor value, so the old subscribers are gone. Delegates are shared when a field is actually visited (`symbols.cs:223-225`); an explicit delegate field is copied, and a field-like event never becomes one of those fields. Keeping the skip matches the metadata path and `ObservableCollection`, and the Design sentence should say subscribers are not copied. `cloning.md:75` already says that, and only for implementation assemblies.

Status: complete
