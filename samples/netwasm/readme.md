# State and signals

Run `./samples/netwasm/run.sh` from the repository root with Bash, Python 3 and .NET SDK 11.0.1xx.
Open http://127.0.0.1:8188/ in a browser with WebAssembly exception support. Set PORT to override the port.
The script publishes the Release sample and serves that directory on loopback until Ctrl+C.
Run one publish at a time. See the [adapter readme](../../source/timewarp-state-netwasm/readme.md) for registration, packaging and the SDK license.

The sample uses generated State and Mediator factories with a service provider owned by the dashboard.
For an automated check, run these commands in another terminal from the repository root.

```bash
playwright-cli open http://127.0.0.1:8188/ --browser=chromium
playwright-cli run-code --filename=samples/netwasm/smoke.mjs
playwright-cli close
```

1. Click **Increment** and **Save async**. Both values reach 1. Each whole-state binding has 3 reads and each property binding has 2.
2. **Reject save** and **Cancel save** restore the original clone without extra binding reads.
3. **Concurrent** starts a failing save, then increments while the save awaits. The increment survives the earlier save's rejection.
4. **Unmount probe** removes a child component. **Increment** again. Expect **Probe disposed** and counts of 3 and 1. The child selector must stop executing.

5. **Reset** restores both counts to zero in both views.
6. In diagnostics mode, **Test binding failure** throws from a selector during rollback. Expect **Rollback verified · Binding failed** in the status.

Use `./samples/netwasm/run.sh baseline` for a size control with the same UI and simulated outcomes, without State, Mediator or the adapter.
Use `./samples/netwasm/run.sh diagnostics` for full type names and extra catalog and manifest checks.
