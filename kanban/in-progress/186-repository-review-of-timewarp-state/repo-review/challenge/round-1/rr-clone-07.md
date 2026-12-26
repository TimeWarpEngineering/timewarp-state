# RR-clone-07 by grok-4.7 (reviewer-grok)

RR-clone-07 Uphold
A collection kind is named in the enum (`state-clone-collection-kind.cs:11-40`), the catalog rows (`state-clone-type-catalog.cs:228-267`), `IsDictionaryKind` and `IsImmutableKind` (`state-clone-planner.collections.cs:84-102`), the separate immutable-dictionary share test (`:39`), `HasSourceComparer` (`state-clone-planner.construction.cs:131-137`), the construction and add switches (`collections.cs:120-183`, `:230-293`, `:313-334`), and the interface case-name arrays (`:410-440`). Nothing ties those lists together. The dictionary switch ends in `default`, and a kind that misses the enumerable switch falls through into the generic constructor, so a missing arm still emits code. `ReadOnlyDictionary` is on the dictionary lists and is built with `new(source.Count)` and no comparer (`:145-148`), while the other dictionary arms pass `source.Comparer`. Adding `OrderedDictionary<TKey,TValue>` or `ReadOnlySet<T>` means editing this set of sites. One row per kind, with metadata name, dictionary, immutable, comparer, construction, and add, and with the case lists and predicates derived from it, is the small fix. A required member on that row makes an incomplete row a compile error. The emit bodies differ per kind, and the row's construction and add fields are where that difference belongs.


Status: complete
