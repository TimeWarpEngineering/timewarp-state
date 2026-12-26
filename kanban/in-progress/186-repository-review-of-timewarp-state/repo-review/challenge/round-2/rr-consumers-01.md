# RR-consumers-01 by gpt-6.3-astra (reviewer-codex)

RR-consumers-01 Revise

**Corrected claim — Opportunity.** All five tutorials contain documentation drift that prevents their pasted instructions from producing a working application against the current repository.

The three 00 tutorials and tutorial 02 override `Handle` with `Task`. Their corresponding sample handlers return `ValueTask`. The 00 tutorials also specify .NET 10 and Mediator beta.2, while `Directory.Build.props:16` and `Directory.Packages.props:13` specify `net11.0` and beta.13. Auto and Server omit the Blazor package from their installation commands.

Tutorial 03’s replacement `Program.cs` omits the three registrations present in `sample-03-wasm/program.cs:28-33`. `TwBreadcrumb.razor:26` resolves `RouteState`, whose constructor requires the reconciler registered by `service-collection-extensions.cs:26`. Failure can occur during rendering. The debugging snippet also accesses nonexistent or private members. Tutorial 02’s display helper produces blank labels for its nested `Action` classes without causing a startup failure.

The trigger is produced by the instructions in `samples/03-routing/wasm/ai.prompt.md`. The evidence supports documentation drift under `tw-review-standards`. Include compiled sample code in the tutorials, correct installation and prerequisite instructions, and validate documentation includes and links.


Status: complete
