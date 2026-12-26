# RR-inspector-04 by grok-4.7 (reviewer-grok)

RR-inspector-04 Uphold
`Shape` (`state-diff.cs:203-233`) turns `{}` and `[]` into `Branch` (`state-diff.cs:247-254`) with an empty child list and no text. `StateDiffView` treats "branch" as `Children.Count > 0` (`StateDiffView.razor:10`), so an empty collection is rendered as a leaf and prints `AfterText` or `BeforeText`, both null (`StateDiffView.razor:56-75`). An init row has no previous snapshot, so `Compare` adds the whole tree and an empty property reads as a name with no value. The same `Shape` path is used for a removed empty collection. `StateTreeView.razor:33` prints `[0]` or `{0}` because the tree node records array versus object. A non-empty collection still has children and is unaffected. Setting the text to `[]` or `{}`, or using the tree's branch and scalar types, removes the empty case.


Status: complete
