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
- `./samples/netwasm/run.sh diagnostics` also runs five startup checks. Expect `manifest OK`. Default assembly discovery, explicit module initialization, catalog lookup and Microsoft DI activation report errors. The NW1019 warnings during publish concern assembly attribute lookup in the catalog check.

The experiment targets `net11.0-netwasm`. It links the checkout's State sources, builds the local clone generator and restores TimeWarp.Mediator and its generator at the centrally pinned version.
The local Directory.Build.props isolates the sample from the shipping target. Only diagnostics uses the full Microsoft DI package.
The explicit service map depends on generated internal names and the registry update helper assumes single-threaded startup. Neither belongs in a general-purpose consumer.
See task 188's `report/analysis.md` for measurements and proposed changes.
