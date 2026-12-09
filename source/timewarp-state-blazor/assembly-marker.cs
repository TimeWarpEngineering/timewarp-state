#region Purpose
// Declares TimeWarp.State.Blazor's mediator membership and the Blazor-only ClientPipeline behaviors.
#endregion

#region Design
// RenderSubscriptions (order 400) are woven from this assembly so TimeWarp.State has no Blazor
// reference. StateInitialization at order 200 and StateTransaction at order 300 stay in TimeWarp.State. Order is
// compared across assemblies. AssemblyMarker locates this assembly.

// Referencing this package joins these behaviors to the host's generated mediator.
// A console host that references only TimeWarp.State does not weave them.
#endregion

[assembly: MediatorAssembly]
[assembly: MediatorScope(typeof(ClientPipeline))]
[assembly: MediatorBehavior(typeof(RenderSubscriptionsPostProcessor<,>), order: 400, Scope = typeof(ClientPipeline))]

namespace TimeWarp.State.Blazor;

public sealed class AssemblyMarker;
