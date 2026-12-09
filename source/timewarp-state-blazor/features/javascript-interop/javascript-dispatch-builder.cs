#region Purpose
// Fluent builder used by AddJavaScriptDispatch to allow actions for JavaScript dispatch.
#endregion

#region Design
// Sealed with an internal constructor, so it is only created over the shared JavaScriptDispatchRegistry. The
// non-generic Allow checks IAction at runtime; the generic one enforces it with a constraint.

// Allows JavaScript to dispatch TAction by its full name,
// assembly-qualified name, or alias.
// Optional short, stable wire name, for example "Counter.Increment".
#endregion

namespace TimeWarp.Features.JavaScriptInterop;

public sealed class JavaScriptDispatchBuilder
{
  private readonly JavaScriptDispatchRegistry RegistryJavaScriptDispatchRegistry;

  internal JavaScriptDispatchBuilder(JavaScriptDispatchRegistry javaScriptDispatchRegistry)
  {
    RegistryJavaScriptDispatchRegistry = javaScriptDispatchRegistry;
  }

  public JavaScriptDispatchBuilder Allow<TAction>(string? alias = null)
  where TAction : class, IAction
  {
    RegistryJavaScriptDispatchRegistry.Add(typeof(TAction), alias);
    return this;
  }

  public JavaScriptDispatchBuilder Allow(Type actionType, string? alias = null)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    if (!typeof(IAction).IsAssignableFrom(actionType))
    {
      throw new ArgumentException($"'{actionType.FullName}' is not an action. Only {nameof(IAction)} types can be dispatched from JavaScript.", nameof(actionType));
    }

    RegistryJavaScriptDispatchRegistry.Add(actionType, alias);
    return this;
  }
}
