#region Purpose
// JsonRequestHandler.InitAsync runs once, and Dispose does not throw when called twice or before init.
#endregion

#region Design
// A script runtime counts InitializeJavaScriptInterop calls. Task 063 fixed a leaked DotNetObjectReference
// without a regression test; the second InitAsync must not create another root.

// BL0016: this class is a test double for the JS runtime; its own calls are not real interop to guard.
#endregion

namespace JsonRequestHandlerLifecycle_;

public class Should_
{
  public async Task Init_Once_And_Dispose_Twice()
  {
    ScriptRuntime scriptRuntime = new();
    JsonRequestHandler jsonRequestHandler = new
    (
      NullLogger<JsonRequestHandler>.Instance,
      new UnusedSender(),
      scriptRuntime,
      new TimeWarpStateOptions(new ServiceCollection()),
      new JavaScriptDispatchRegistry()
    );

    await jsonRequestHandler.InitAsync();
    await jsonRequestHandler.InitAsync();
    scriptRuntime.InitCalls.ShouldBe(1);

    jsonRequestHandler.Dispose();
    jsonRequestHandler.Dispose();

    await jsonRequestHandler.InitAsync();
    scriptRuntime.InitCalls.ShouldBe(1);
  }

#pragma warning disable BL0016
  private sealed class ScriptRuntime : IJSRuntime
  {
    public int InitCalls { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      if (identifier != "InitializeJavaScriptInterop")
      {
        throw new InvalidOperationException(identifier);
      }

      InitCalls++;
      return new ValueTask<TValue>(default(TValue)!);
    }
  }
#pragma warning restore BL0016

  private sealed class UnusedSender : ISender<ClientPipeline>
  {
    public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException();

    public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest =>
      throw new NotSupportedException();

    public ValueTask<object?> Send(object request, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException();
  }
}
