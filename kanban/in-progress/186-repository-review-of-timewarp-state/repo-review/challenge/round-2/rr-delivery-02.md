# RR-delivery-02 by gpt-6.3-astra (reviewer-codex)

RR-delivery-02 Revise

**Corrected claim.** Violation. The eight packable libraries produce portable symbol packages that the release pipeline excludes.

`source/Directory.Build.props:23–29` enables separate symbols. `timewarp-state-devtools-app.csproj:9–11` explicitly disables them, disproving “every package.” Both `workflow.yml:166` and `ci-command.cs:98–99` select only `.nupkg` files. Consequently, the promoted artifacts lack the separate symbols needed for Source Link debugging. The recorded NuGet lookups corroborate this.

Embed symbols in library assemblies, remove the separate symbol settings, and verify embedded symbols in the packaged libraries.


Status: complete
