#region Purpose
// Opts one field or auto-property out of deep clone and into copy-by-reference.
#endregion

#region Design
// Injected services (ILogger<T>, HttpClient, NavigationManager, IJSRuntime) have no clone the generator can emit.
// [IgnoreDataMember] leaves the constructor's default, which is null, and that null becomes the live state.
// [CloneShared] assigns the member from the source after construction, so the clone keeps the same instance.
// The attribute wins over IgnoreDataMember, NonSerialized, and JsonIgnore. Those attributes govern
// serialization; they do not null a member that is also marked [CloneShared].
// Construction passes default arguments, so a service parameter must accept null.

// Copies this field or auto-property by reference when the state is cloned.
// The generated clone assigns the member from the source and does not walk its type.
// Use this for an injected service such as ILogger<T>, HttpClient,
// NavigationManager, or IJSRuntime. Construction passes default for each
// parameter, so a constructor that takes the service must accept null; the member is assigned
// after construction. IgnoreDataMember, NonSerialized, and JsonIgnore leave
// the constructor value. When a member has both, CloneSharedAttribute wins for cloning.
#endregion

namespace TimeWarp.State;

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
public sealed class CloneSharedAttribute : Attribute;
