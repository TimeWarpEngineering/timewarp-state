# RR-generator-06 by grok-4.7 (reviewer-grok)

RR-generator-06 Revise
The copy is behind the pinned Mediator, and the cited commit is real. `eddcce96` is `fix: resolve request-pattern names past inaccessible duplicates in references`, and it is in `v15.0.0-beta.11`. State pins `TimeWarp.Mediator` 15.0.0-beta.13 (`Directory.Packages.props:13`). That tag's `request-pattern.type-names.cs` falls back through `GetTypesByMetadataName` to the single type the host assembly can access. State's `ResolveDotted` (`declared-action-facts.templates.cs:149-163`) returns null after `GetTypeByMetadataName`, and the file's Design says the mirror is 15.0.0-beta.10.

The impact sentence does not match that change. For `IRequest<T>`, `ResponseName` (`templates.cs:195-202`) returns the type-argument source text once `IRequest`1` resolves. A duplicate of the response type, which is the beta.11 case (`Ns.SharedProblemDetails` / `Ns.CreateThing+Response`), does not clear the manifest response. `RuntimeName` (`templates.cs:166-178`) always returns a string, so the handler field is not dropped. The lookups that do miss are `TryPlace` (`declared-action-facts.cs:175`), which drops the declared action when the state container does not resolve, the "already in source" skip (`declared-action-extractor.cs:61`), which then treats the request as absent, and `ResponseName` when the request interface itself or `IRequest`1` does not resolve (`templates.cs:205-207`). No org compilation with that duplicate was shown.

Corrected claim: Opportunity. State's beta.10 copy of Mediator's request-pattern reader has no accessible-duplicate fallback, so a metadata name duplicated by an inaccessible type is missed by `TryPlace`, by the source-skip, and by `ResponseName` for the request interface. Port `ByMetadataName`, or take the reader from Mediator and delete the copy. The beta.11 response-argument case does not blank the manifest response or handler strings.


Status: complete
