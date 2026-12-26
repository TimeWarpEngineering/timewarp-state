# RR-core-10 by grok-4.7 (reviewer-grok)

RR-core-10 Uphold
`GetComponentOrder` at `service-collection-extensions.log-timewarp-state-middleware.cs` lines 56–66 null-checks the service collection and never reads its descriptors. It returns an empty list unless the type is `IPipelineBehavior<,>`, then returns `PipelineBehaviorRegistry.BehaviorNames()`. That list is the static `CurrentSnapshot` replaced by `Read` at `pipeline-behavior-registry.cs` lines 28–40. The Design at lines 7–10 says the method keeps its signature and that the collection is not scanned. In this repo the only call is `log-timewarp-state-middleware-tests.cs` lines 55–56. `LogTimeWarpStateMiddleware` also null-checks the collection and ignores it, at lines 32–34. The test-app server and client call that logger, at `test-app-server/program.cs` line 42 and `test-app-client/program.cs` line 35. A search of the local TimeWarp worktrees found no other `GetComponentOrder`. `pipeline-behavior-registry-tests.cs` also calls `Read`, so two tests in one process share the snapshot. Deleting the method and the static snapshot, and logging from the parser’s return value, removes that shared answer. The two hosts would take the new logger shape.


Status: complete
