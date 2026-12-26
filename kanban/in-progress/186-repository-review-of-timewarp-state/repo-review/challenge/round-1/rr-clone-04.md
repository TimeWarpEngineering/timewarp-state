# RR-clone-04 by grok-4.7 (reviewer-grok)

RR-clone-04 Uphold

`ReadOnlyDictionary` is rebuilt as `new Dictionary<K,V>(source.Count)` and then wrapped (`collections.cs:145-148`). `Dictionary(int)` uses the default key comparer. A wrapper around a dictionary built with `StringComparer.OrdinalIgnoreCase` therefore stops matching a different casing after the first clone. Frozen, immutable, sorted, and concurrent dictionaries pass `source.Comparer` or `source.KeyComparer` (`collections.cs:125`, `132`, `156-158`). `ReadOnlyDictionary` has no public comparer; its protected `Dictionary` getter returns the wrapped `IDictionary<K,V>`, and the existing dictionary dispatch already copies `Dictionary<K,V>` with `source.Comparer` (`collections.cs:132`). Wrapping that clone keeps both the comparer and the runtime dictionary type for the stated trigger. A subclass is already rejected at lines 139-142. `cloning.md` puts `ReadOnlyDictionary` in the list introduced by "their comparers are shared" (`cloning.md:45-49`), which this emit does not do.


Status: complete
