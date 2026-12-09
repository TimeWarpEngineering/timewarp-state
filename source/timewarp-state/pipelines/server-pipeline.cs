#region Purpose
// Marker type that names the server request pipeline, separate from the Blazor store.
#endregion

#region Design
// Empty sealed marker for ISender/IPublisher/AddGeneratedMediator and MediatorScope. Server API
// handlers and requests use this scope so they never pass through ClientPipeline store behaviors.
// Cross-scope Send of a ClientPipeline action is the TWM004 compile error.

// Marker type that names the server pipeline: request handlers that run on the server (API endpoints,
// background processing) and must not pass through the TimeWarp.State store behaviors.
// Assign server handlers, requests or a whole assembly with [MediatorScope(typeof(ServerPipeline))],
// register the pipeline with the generated AddGeneratedMediator<ServerPipeline>() and inject
// ISender<ServerPipeline> / IPublisher<ServerPipeline>. The Blazor store pipeline
// is ClientPipeline.
#endregion

namespace TimeWarp.State;

public sealed class ServerPipeline;
