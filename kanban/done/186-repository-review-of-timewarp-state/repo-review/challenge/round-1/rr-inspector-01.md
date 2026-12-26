# RR-inspector-01 by grok-4.7 (reviewer-grok)

RR-inspector-01 Uphold
`FoldThrough` (`inspector-log.cs:95-118`) and `TryGetPreviousSnapshot` (`inspector-log.cs:138-182`) read only `Entries`. `Trim` (`inspector-log.cs:403-413`) drops the oldest rows at 500 and does not update `LatestByStoreAndState`. `AppendVisible` notes the new snapshot before the trim, so the previous value is overwritten in the index and is already gone from `Entries` when the earlier row has left the window. `DiffFor` (`inspector-view.cs:114-125`) then passes a null previous JSON, and `StateDiff.Compare` (`state-diff.cs:55-58`) marks the whole tree added with `Initial` true. `DiffPanel.razor:38-41` shows "No earlier snapshot of this state." `KeepAnIdleStatesSnapshotAfterItsEntryIsTrimmed` shows `FoldCurrent` still has the idle state; `InspectorView.Create` (`inspector-view.cs:49-53`) switches a selected row to `FoldThrough`, and `StatePanel.razor:22` titles that "State after action", so the idle state disappears. Design already limits `FoldThrough` to visible entries. The page does not. Storing the previous snapshot on the row before `Note`, and either seeding the fold from the last dropped snapshot or saying older states are missing, matches the two failures. A snapshot still inside the 500 rows still diffs correctly (`inspector-log-tests.cs:59-61`).


Status: complete
