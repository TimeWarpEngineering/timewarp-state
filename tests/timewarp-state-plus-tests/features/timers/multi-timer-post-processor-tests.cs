#region Purpose
// Recursion: MultiTimerPostProcessor skips IInternalAction so ResetTimersOnActivity is sent once.
#endregion

#region Design
// Builds MultiTimerPostProcessor instances for a user action, the reset action, and the action tracking start/complete
// actions with a RecordingSender. OnSend lets a test re-enter the processor to simulate nested dispatch.
#endregion

// ReSharper disable UnusedType.Global
namespace MultiTimerPostProcessor_;

public class MultiTimerPostProcessor_Should
{
  public async Task Keep_The_Response_When_Reset_Fails()
  {
    ProcessorHarness processorHarness = new();
    processorHarness.SenderRecordingSender.OnSend = (_, _) => throw new InvalidOperationException();
    object response = new();
    object result = await processorHarness.UserProcessorMultiTimerPostProcessor.Handle
    (
      new UserRequest(), (_, _) => ValueTask.FromResult(response), CancellationToken.None
    );
    result.ShouldBeSameAs(response);
    processorHarness.SenderRecordingSender.Sent.Count.ShouldBe(1);
  }

  public async Task Dispatch_Reset_Once_For_User_Request_And_Skip_On_Internal()
  {
    ProcessorHarness processorHarness = new();

    await processorHarness.UserProcessorMultiTimerPostProcessor.Handle
    (
      new UserRequest(),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    processorHarness.SenderRecordingSender.Sent.Count.ShouldBe(1);
    processorHarness.SenderRecordingSender.Sent[0].ShouldBeOfType<TimerState.ResetTimersOnActivityActionSet.Action>();

    await processorHarness.ResetProcessorMultiTimerPostProcessor.Handle
    (
      (TimerState.ResetTimersOnActivityActionSet.Action)processorHarness.SenderRecordingSender.Sent[0],
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    processorHarness.SenderRecordingSender.Sent.Count.ShouldBe(1);
  }

  public async Task Skip_Reset_For_Start_And_Complete_Processing()
  {
    ProcessorHarness processorHarness = new();
    UserRequest userRequest = new();

    await processorHarness.StartProcessorMultiTimerPostProcessor.Handle
    (
      new ActionTrackingState.StartProcessingActionSet.Action(userRequest),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    await processorHarness.CompleteProcessorMultiTimerPostProcessor.Handle
    (
      new ActionTrackingState.CompleteProcessingActionSet.Action(userRequest),
      (_, _) => new ValueTask<object>(new object()),
      CancellationToken.None
    );

    processorHarness.SenderRecordingSender.Sent.ShouldBeEmpty();
  }

  public async Task Terminate_When_Nested_Dispatch_Runs_The_Same_Processor()
  {
    ProcessorHarness processorHarness = new();
    processorHarness.SenderRecordingSender.OnSend = async (request, cancellationToken) =>
    {
      if (request is TimerState.ResetTimersOnActivityActionSet.Action resetAction)
      {
        await processorHarness.ResetProcessorMultiTimerPostProcessor.Handle
        (
          resetAction,
          (_, _) => new ValueTask<object>(new object()),
          cancellationToken
        );
      }
    };

    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(2));
    await processorHarness.UserProcessorMultiTimerPostProcessor.Handle
    (
      new UserRequest(),
      (_, _) => new ValueTask<object>(new object()),
      cancellationTokenSource.Token
    );

    processorHarness.SenderRecordingSender.Sent.Count.ShouldBe(1);
    processorHarness.SenderRecordingSender.Sent[0].ShouldBeOfType<TimerState.ResetTimersOnActivityActionSet.Action>();
  }

  private sealed class UserRequest : IAction;

  private sealed class ProcessorHarness
  {
    public RecordingSender SenderRecordingSender { get; }
    public MultiTimerPostProcessor<UserRequest, object> UserProcessorMultiTimerPostProcessor { get; }
    public MultiTimerPostProcessor<TimerState.ResetTimersOnActivityActionSet.Action, object> ResetProcessorMultiTimerPostProcessor { get; }
    public MultiTimerPostProcessor<ActionTrackingState.StartProcessingActionSet.Action, object> StartProcessorMultiTimerPostProcessor { get; }
    public MultiTimerPostProcessor<ActionTrackingState.CompleteProcessingActionSet.Action, object> CompleteProcessorMultiTimerPostProcessor { get; }

    public ProcessorHarness()
    {
      SenderRecordingSender = new();
      UserProcessorMultiTimerPostProcessor = new(NullLogger<MultiTimerPostProcessor<UserRequest, object>>.Instance, SenderRecordingSender);
      ResetProcessorMultiTimerPostProcessor = new
      (
        NullLogger<MultiTimerPostProcessor<TimerState.ResetTimersOnActivityActionSet.Action, object>>.Instance,
        SenderRecordingSender
      );
      StartProcessorMultiTimerPostProcessor = new
      (
        NullLogger<MultiTimerPostProcessor<ActionTrackingState.StartProcessingActionSet.Action, object>>.Instance,
        SenderRecordingSender
      );
      CompleteProcessorMultiTimerPostProcessor = new
      (
        NullLogger<MultiTimerPostProcessor<ActionTrackingState.CompleteProcessingActionSet.Action, object>>.Instance,
        SenderRecordingSender
      );
    }
  }

  private sealed class RecordingSender : ISender<ClientPipeline>
  {
    public List<object> Sent { get; } = [];
    public Func<object, CancellationToken, Task>? OnSend { get; set; }

    public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
      return new ValueTask<TResponse>(RecordAndReturn<TResponse>(request, cancellationToken));
    }

    public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
    {
      return new ValueTask(Record(request, cancellationToken));
    }

    public async ValueTask<object?> Send(object request, CancellationToken cancellationToken = default)
    {
      await Record(request, cancellationToken);
      return null;
    }

    private async Task Record(object request, CancellationToken cancellationToken)
    {
      Sent.Add(request);
      if (OnSend is not null)
      {
        await OnSend(request, cancellationToken);
      }
    }

    private async Task<TResponse> RecordAndReturn<TResponse>(object request, CancellationToken cancellationToken)
    {
      await Record(request, cancellationToken);
      return default!;
    }
  }
}
