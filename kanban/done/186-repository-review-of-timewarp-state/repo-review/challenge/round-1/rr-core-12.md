# RR-core-12 by grok-4.7 (reviewer-grok)

RR-core-12 Uphold
The test Design at `no-blazor-dependency-tests.cs` lines 6–8 says a `PackageReference` the compiler was given still appears in `GetReferencedAssemblies` when no type from it is used. The inspected-app Design at `program.cs` line 6 says the opposite, and the property at lines 20–21 keeps `TimeWarp.State.DevTools.Export` by a real use because a discarded `typeof` or a const read is dropped. The test still fails when core code uses Blazor or `JSInterop`, because that use is written into the manifest. A public `PackageReference` is a separate check: `NuspecDependencyAllowList` allows `TimeWarp.State` only `TimeWarp.Mediator`, and `AllowEachPublicPackageReferenceOfEveryPackableProject` rejects any other public id. `IsPrivate` treats `PrivateAssets="all"` as private, so an unused private reference is in neither the manifest nor that list. Correcting the Design and pointing at the allow-list test matches both checks.

ORACLE_RESULT: Done

Status: complete
