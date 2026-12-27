#region Purpose
// Lets MSTest run the end-to-end tests in parallel at method level.
#endregion

#region Design
// Each test gets its own Playwright page, so tests do not share browser state.
// Limit concurrent cold WebAssembly downloads on shared CI hosts even when they report many CPUs.
#endregion

[assembly: Parallelize(Workers = 4, Scope = ExecutionScope.MethodLevel)]
