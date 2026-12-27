#region Purpose
// Exercise render decisions through ComponentBase, including asynchronous completion and event dispatch.
#endregion

#region Design
// HtmlRenderer runs the real lifecycle on its dispatcher. The probe records accepted requests in ShouldRender
// because the initial render bypasses that hook and static rendering does not call OnAfterRender.
#endregion

namespace RenderReasonTests;

using Reason = TimeWarp.State.TimeWarpStateComponent.RenderReasonCategory;

public class Should_
{
  public static async Task Preserve_The_Request_Reason_And_Render_An_Event_After_A_Rejected_Trigger()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
    serviceCollection.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [typeof(TimeWarpStateOptions).Assembly]);
    serviceCollection.AddTimeWarpStateBlazor();
    RegisterRenderTrigger.TestStore testStore = new();
    serviceCollection.AddSingleton<IStore>(testStore);
    serviceCollection.AddCascadingValue(_ => "private value");
    RenderProbe renderProbe = new();
    serviceCollection.AddSingleton(renderProbe);

    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await using (Microsoft.AspNetCore.Components.Web.HtmlRenderer htmlRenderer = new(serviceProvider, NullLoggerFactory.Instance))
    await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      await htmlRenderer.RenderComponentAsync<ProbeComponent>();
      ProbeComponent probeComponent = renderProbe.ProbeComponent;
      probeComponent.InitialRenderReasonCategory.ShouldBe(Reason.ParameterChanged);
      probeComponent.InitialDetail.ShouldBe("Parameter 'Message' changed: Null value change");
      probeComponent.Reasons.ShouldBeEmpty();

      renderProbe.InitialMessage = "private value";
      await htmlRenderer.RenderComponentAsync<ProbeComponent>();
      probeComponent = renderProbe.ProbeComponent;
      probeComponent.InitialRenderReasonCategory.ShouldBe(Reason.None);
      probeComponent.Reasons.ShouldBe(new[] { Reason.Event });
      probeComponent.Reasons.Clear();

      TaskCompletionSource loadedTaskCompletionSource = new();
      probeComponent.Load = loadedTaskCompletionSource.Task;
      Task load = probeComponent.SetParametersAsync(ParameterView.Empty);
      load.IsCompleted.ShouldBeFalse();
      probeComponent.Reasons.ShouldBeEmpty();
      loadedTaskCompletionSource.SetResult();
      await load;
      probeComponent.Reasons.ShouldBe(new[] { Reason.Event });

      probeComponent.ShouldReRender(typeof(IState)).ShouldBeTrue();
      probeComponent.ReRender();
      probeComponent.ReRender();
      probeComponent.RequestDirectRender();

      testStore.SetState(new ProbeState());
      testStore.SetState(new ProbeState());
      probeComponent.Watch();
      probeComponent.ShouldReRender(typeof(ProbeState)).ShouldBeTrue();
      probeComponent.ReRender();
      probeComponent.Accept = false;
      probeComponent.ShouldReRender(typeof(ProbeState)).ShouldBeFalse();
      await EventCallback.Factory.Create(probeComponent, () => { }).InvokeAsync();
      probeComponent.Reasons.ShouldBe(new[]
      {
        Reason.Event, Reason.Subscription, Reason.Forced, Reason.StateHasChanged, Reason.RenderTrigger, Reason.Event
      });
    });

    renderProbe.ProbeComponent.ComponentCancellationToken.IsCancellationRequested.ShouldBeTrue();
  }
}

[NotTest]
public sealed class RenderProbe
{
  public string? InitialMessage { get; set; }
  public ProbeComponent ProbeComponent { get; set; } = null!;
}

[NotTest]
public sealed class ProbeComponent(RenderProbe renderProbe) : TimeWarpStateComponent
{
  [CascadingParameter] private string? Message { get; set; } = renderProbe.InitialMessage;
  public Reason InitialRenderReasonCategory { get; private set; }
  public string? InitialDetail { get; private set; }
  public List<Reason> Reasons { get; } = [];
  public Task Load { get; set; } = Task.CompletedTask;
  public CancellationToken ComponentCancellationToken => CancellationToken;
  public bool Accept { get; set; } = true;

  protected override void OnInitialized()
  {
    base.OnInitialized();
    renderProbe.ProbeComponent = this;
    InitialRenderReasonCategory = RenderReason;
    InitialDetail = RenderReasonDetail;
  }

  protected override async Task OnParametersSetAsync()
  {
    await base.OnParametersSetAsync();
    if (renderProbe.InitialMessage != null) await Task.Yield();
    await Load;
  }

  protected override bool CheckPrimitiveParameterChanged(object? currentValue, object? newValue) =>
    base.CheckPrimitiveParameterChanged(currentValue, newValue);

  public void Watch() => RegisterRenderTriggerCondition<ProbeState>(_ => Accept);
  public void RequestDirectRender() => StateHasChanged();

  protected override bool ShouldRender()
  {
    if (!base.ShouldRender()) return false;
    Reasons.Add(RenderReason);
    return true;
  }
}

[NotTest]
public sealed class ProbeState : IState
{
  public ISender<ClientPipeline> Sender { get; set; } = null!;
  public Guid Guid { get; } = Guid.Empty;
  public void Initialize() => throw new NotImplementedException();
  public void CancelOperations() => throw new NotImplementedException();
}
