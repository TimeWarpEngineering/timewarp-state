# RR-inspector-03 by grok-4.7 (reviewer-grok)

RR-inspector-03 Uphold
`StoreSelection.Default` (`store-selection.cs:37-49`) treats the first non-prerender store in `ListStores` order as the newest. `OrderStores` (`inspector-log.cs:337-347`) sorts by `FirstSequence` descending. `CollectStores` (`inspector-log.cs:298-311`) recomputes that minimum from the surviving rows and from each state's latest snapshot. No field stores the store's first span. After the cap, two live stores that alternate and have no idle snapshot trade the oldest remaining row, so the default store changes on every new row and returns to the store that started earlier. An idle snapshot still in `LatestByStoreAndState` holds `FirstSequence` at that old sequence, which is why the finding excludes it. Design and `FollowLiveHelp` say the order is first-span and that follow-live switches only when a newer store appears. Recording the first sequence once, and not recomputing it from trimmed rows, is the fix. A prerender store is skipped by `Default` and is not this trigger.


Status: complete
