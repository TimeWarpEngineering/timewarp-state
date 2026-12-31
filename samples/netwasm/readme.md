# State and signals

Run `./samples/netwasm/run.sh` from the repository root and open http://127.0.0.1:8188/.
Use Bash, Python 3, .NET SDK 11.0.1xx and a browser with WebAssembly exception support.
The first run restores packages from the repository’s NuGet sources. Check the [NetWasm tool license](https://www.nuget.org/packages/NetWasm.Sdk/0.18.1/License) before use.
The script builds a local Release site, serves only that directory on loopback and stops on Ctrl+C.
Set `PORT` to change the port. Run one publish at a time.

Click **Increment**, **Save async**, then **Reject save**, waiting for each result.
Both values should finish at 1. The whole-state panels should each show 3 reads,
the property panels 2 each. The last status should be **Rollback verified**.

- `./samples/netwasm/run.sh baseline` removes both TimeWarp libraries and generators. It simulates the same UI operations with a local copy. Its status labels are controls, not pipeline evidence.
- `./samples/netwasm/run.sh diagnostics` adds four startup checks. Expect `registration OK. catalog OK. manifest OK.` The separate mediator activation check still reports `PlatformNotSupportedException` because its generated registrations require reflection metadata.

The experiment targets `net11.0-netwasm` and references the State project and clone generator directly. The local Directory.Build.props isolates the sample from the shipping target. Only diagnostics uses the full Microsoft DI package.

For reflection-free startup, pass the generated method from the namespace named after your assembly. Repeat for each assembly with states. For assemblies with catalog actions, pass their generated entries directly.

```csharp
services.AddGeneratedTimeWarpState(Probe.GeneratedStateRegistration.Register);
services.AddGeneratedActionCatalog(MyActions.GeneratedActionCatalog.All);
```

The probe has no catalog actions, so diagnostics supplies an empty list. Engine invokes the generated state and store factories and keeps an explicit service map for the mediator until its generator supports closed activation. The map depends on internal generated names. See task 188's `report/analysis.md` for the original measurements.
