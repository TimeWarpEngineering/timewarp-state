# State and signals

Run `./samples/netwasm/run.sh` from the repository root and open http://127.0.0.1:8188/.
Use Bash, Git, Python 3, .NET SDK 11.0.1xx and a browser with WebAssembly exception support.
The first run needs GitHub and NuGet. Check the [NetWasm tool license](https://www.nuget.org/packages/NetWasm.Sdk/0.17.1/License) before use.
The script builds a local Release site, serves only that directory on loopback and stops on Ctrl+C.
Set `PORT` to change the port. Run one publish at a time.

Click **Increment**, **Save async**, then **Reject save**, waiting for each result.
Both values should finish at 1. The whole-state panels should each show 3 reads,
the property panels 2 each. The last status should be **Rollback verified**.

- `./samples/netwasm/run.sh baseline` removes both TimeWarp libraries and generators. It simulates the same UI operations with a local copy. Its status labels are controls, not pipeline evidence.
- `./samples/netwasm/run.sh diagnostics` also runs five startup checks. Expect failures for default assembly discovery, explicit module initialization, catalog, manifest and Microsoft DI activation. NW1019 warnings are expected in this mode.

The experiment links the checkout's core sources and builds its clone generator. It clones the pinned Mediator tag into ignored `bin/mediator`, compiles its contracts locally and uses its matching generator package.
The local Directory.Build.props isolates the sample from the shipping target. The diagnostics mode overrides DI to match .NET 10.
The explicit service map depends on generated internal names and the registry update helper assumes single-threaded startup. Neither belongs in a general-purpose consumer.
See task 188's `report/analysis.md` for measurements and proposed changes.
