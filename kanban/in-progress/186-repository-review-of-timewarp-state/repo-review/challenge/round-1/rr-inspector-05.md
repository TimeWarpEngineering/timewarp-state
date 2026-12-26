# RR-inspector-05 by grok-4.7 (reviewer-grok)

RR-inspector-05 Uphold
`TabStrip.razor:18` passes a bool to `aria-selected`. For an element, `RenderTreeBuilder.AddAttribute` omits false and stores true as a bool (server) or `""` (WebAssembly). `RenderBatchWriter` then encodes a bool true as `""` and a bool false as null. The selected tab is rendered as `aria-selected=""`, and the others omit the attribute. WAI-ARIA 1.2 allows only the tokens `true` and `false` for `aria-selected`; an empty value is not selected. `StateTreeView.razor:29` and `StateDiffView.razor:40` already write the strings `"true"` and `"false"` for `aria-expanded`. Writing those strings here is the fix. The tabs are produced on every inspector render.

ORACLE_RESULT: Done

Status: complete
