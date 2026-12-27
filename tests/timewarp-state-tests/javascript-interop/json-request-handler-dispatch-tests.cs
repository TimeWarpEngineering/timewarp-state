#region Purpose
// Proves JsonRequestHandler.Handle dispatches only allow-listed actions and fails closed otherwise.
#endregion

#region Design
// Builds a JsonRequestHandler from a small ServiceCollection (AddTimeWarpState over this assembly) with a
// RecordingSender and a no-op IJSRuntime; each test configures the allow-list with AddJavaScriptDispatch. Nested
// action types cover missing constructors, throwing setters and non-actions.
#endregion

namespace JsonRequestHandlerDispatchTests;

public class Should_
{
  private const string IncrementWireName =
    "JsonRequestHandlerDispatchTests.Should_+IncrementAction, timewarp-state-tests, Version=9.9.9.9, Culture=neutral, PublicKeyToken=null";

  public async Task Dispatch_An_Allowed_Action_By_Assembly_Qualified_Name()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()));

    await jsonRequestHandler.Handle(IncrementWireName, """{"amount":7}""");

    recordingSender.Sent.ShouldHaveSingleItem().ShouldBeOfType<IncrementAction>().Amount.ShouldBe(7);
  }

  public async Task Dispatch_An_Allowed_Action_By_Full_Name_And_Alias()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>("Counter.Increment")));

    await jsonRequestHandler.Handle(typeof(IncrementAction).FullName!, """{"amount":1}""");
    await jsonRequestHandler.Handle("Counter.Increment", null);

    recordingSender.Sent.Count.ShouldBe(2);
    recordingSender.Sent[1].ShouldBeOfType<IncrementAction>().Amount.ShouldBe(0);
  }

  public async Task Log_Handled_Only_After_Send_Completes()
  {
    TaskCompletionSource<object?> taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    RecordingSender recordingSender = new(taskCompletionSource.Task);
    RecordingLogger<JsonRequestHandler> recordingLogger = new();
    using JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()), recordingLogger);

    Task dispatch = jsonRequestHandler.Handle(IncrementWireName, "{}");

    recordingSender.Sent.ShouldHaveSingleItem();
    dispatch.IsCompleted.ShouldBeFalse();
    recordingLogger.Entries.ShouldNotContain(logEntry => logEntry.EventId.Id == 202);

    taskCompletionSource.SetResult(null);
    await dispatch;

    recordingLogger.Entries.Where(logEntry => logEntry.EventId.Id == 202).ShouldHaveSingleItem().Message.ShouldBe("Request Handled");
  }

  public async Task Skip_Handled_Log_When_Send_Faults()
  {
    InvalidOperationException expectedInvalidOperationException = new("Dispatch failed");
    RecordingSender recordingSender = new(Task.FromException<object?>(expectedInvalidOperationException));
    RecordingLogger<JsonRequestHandler> recordingLogger = new();
    using JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()), recordingLogger);

    InvalidOperationException actualInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(() => jsonRequestHandler.Handle(IncrementWireName, "{}"));

    actualInvalidOperationException.ShouldBeSameAs(expectedInvalidOperationException);
    recordingLogger.Entries.ShouldNotContain(logEntry => logEntry.EventId.Id == 202);
  }

  public static void Reject_An_Unknown_Name()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()));

    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(typeof(OtherAction).AssemblyQualifiedName!, "{}"));
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Reject_Everything_When_Nothing_Is_Allowed()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, _ => { });

    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(IncrementWireName, """{"amount":7}"""));
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Reject_A_Non_Action_Type()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()));

    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(typeof(NotAnAction).AssemblyQualifiedName!, null));
    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle("System.Diagnostics.Process, System.Diagnostics.Process", null));
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Refuse_To_Allow_A_Non_Action_Type()
  {
    ServiceCollection serviceCollection = new();

    Should.Throw<ArgumentException>(() => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow(typeof(NotAnAction))));
  }

  public static void Reject_Bad_Json()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()));

    InvalidRequestTypeException invalidRequestTypeException =
      Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(IncrementWireName, """{"amount":"seven"}"""));
    invalidRequestTypeException.InnerException.ShouldBeAssignableTo<System.Text.Json.JsonException>();
    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(IncrementWireName, "not json"));
    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(IncrementWireName, "null"));
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Reject_Empty_Json_For_A_Type_Without_A_Parameterless_Constructor()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<NoDefaultConstructorAction>()));

    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(typeof(NoDefaultConstructorAction).FullName!, null));
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Reject_An_Empty_Name()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>()));

    Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle("  ", "{}"));
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Reject_A_Payload_Whose_Setter_Throws()
  {
    RecordingSender recordingSender = new();
    JsonRequestHandler jsonRequestHandler = CreateHandler(recordingSender, serviceCollection => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<ThrowingSetterAction>()));

    InvalidRequestTypeException invalidRequestTypeException =
      Should.Throw<InvalidRequestTypeException>(() => jsonRequestHandler.Handle(typeof(ThrowingSetterAction).FullName!, """{"amount":1}"""));
    invalidRequestTypeException.InnerException.ShouldBeOfType<InvalidOperationException>();
    recordingSender.Sent.ShouldBeEmpty();
  }

  public static void Refuse_An_Alias_That_Collides_And_Leave_The_Registry_Unchanged()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<IncrementAction>());

    Should.Throw<ArgumentException>(() => serviceCollection.AddJavaScriptDispatch(javaScriptDispatchBuilder => javaScriptDispatchBuilder.Allow<OtherAction>(typeof(IncrementAction).FullName)));

    JavaScriptDispatchRegistry javaScriptDispatchRegistry = serviceCollection.BuildServiceProvider().GetRequiredService<JavaScriptDispatchRegistry>();
    javaScriptDispatchRegistry.AllowedTypes.ShouldBe([typeof(IncrementAction)]);
    javaScriptDispatchRegistry.TryResolve(typeof(OtherAction).FullName!, out _).ShouldBeFalse();
  }

  private static JsonRequestHandler CreateHandler
  (
    RecordingSender recordingSender,
    Action<IServiceCollection> configure,
    ILogger<JsonRequestHandler>? logger = null
  )
  {
    ServiceCollection serviceCollection = new();
    configure(serviceCollection);
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(Should_).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();
    ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();

    return new
    (
      logger ?? NullLogger<JsonRequestHandler>.Instance,
      recordingSender,
      new NullJsRuntime(),
      serviceProvider.GetRequiredService<TimeWarpStateOptions>(),
      serviceProvider.GetRequiredService<JavaScriptDispatchRegistry>()
    );
  }

  private sealed class IncrementAction : IAction
  {
    public int Amount { get; set; }
  }

  private sealed class OtherAction : IAction;

  private sealed class NoDefaultConstructorAction : IAction
  {
    public NoDefaultConstructorAction(int amount)
    {
      Amount = amount;
    }

    public int Amount { get; }
  }

  private sealed class ThrowingSetterAction : IAction
  {
    public int Amount { get => 0; set => throw new InvalidOperationException("setter rejects input"); }
  }

  public sealed class NotAnAction
  {
    public int Amount { get; set; }
  }

  private sealed class RecordingSender(Task<object?>? completion = null) : ISender<ClientPipeline>
  {
    public List<object> Sent { get; } = [];

    public ValueTask<object?> Send(object request, CancellationToken cancellationToken = default)
    {
      Sent.Add(request);
      return completion is null ? default : new ValueTask<object?>(completion);
    }

    public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException();

    public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest =>
      throw new NotSupportedException();
  }

  private sealed class NullJsRuntime : IJSRuntime
  {
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
  }
}
