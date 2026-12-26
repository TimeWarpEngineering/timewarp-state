# RR-clone-02 by grok-4.7 (reviewer-grok)

RR-clone-02 Uphold

The immutable and frozen reference-type branches copy elements and only then call `map.Add` (`collections.cs:127-128`, `134-135`, `243-244`, `250`, `261`, `267-268`). `CloneMap.Add` is `Dictionary.Add` (`clone-map.cs:31-36`), so a second insert of the same source throws `ArgumentException`. Object clones are inserted before their fields (`objects.cs:48-58`), so the stated shape completes the inner list clone: `Visible` starts `ImmutableList<Node>` L, a node already in the map points at `Root`, `Root.Children` is the same L, the inner clone finishes and inserts L, and the outer insert throws. Mutable lists insert before their items (`collections.cs:301`), which is why `Preserve_Shared_References_And_Cycles` stays quiet. A second `TryGet` immediately before those `map.Add` calls returns the inner clone and keeps one instance. An `ImmutableList<int>` is `SlotKind.Share` when its elements are shared (`collections.cs:69-73`) and is not cloned. An element that is a struct is not put in the map, so a cycle through that struct overflows the stack instead of throwing `ArgumentException`. `ImmutableArray` is a struct and does not use the map (`collections.cs:214-222`). Those shapes are outside the stated trigger.


Status: complete
