#region Purpose
// Marker type that names the TimeWarp.State store pipeline.
#endregion

#region Design
// Empty sealed marker for ISender/IPublisher/AddGeneratedMediator and MediatorScope/MediatorBehavior.
// Every state action, its handler, and the State pipeline behaviors belong here. Blazor hosts and
// non-UI hosts dispatch through ISender<ClientPipeline>. Server handlers belong to ServerPipeline
// and never run these behaviors; a typed cross-scope Send is TWM004.

// Every state action, its handler and the State pipeline behaviors belong to this pipeline.
// Render subscriptions are woven when the host references TimeWarp.State.Blazor.
// Blazor hosts and non-UI hosts dispatch through ISender<ClientPipeline> /
// IPublisher<ClientPipeline>, and the host registers it with the generated
// AddGeneratedMediator<ClientPipeline>().
// Server-side handlers (API endpoints, background work) belong to ServerPipeline and never
// run the State behaviors. A typed Send of a client action through ISender<ServerPipeline>
// (or the reverse) is the TimeWarp.Mediator compile error TWM004.
#endregion

namespace TimeWarp.State;

public sealed class ClientPipeline;
