#region Purpose
// Closed forms of a generic input subscribe independently and release their own subscriptions.
#endregion

#region Design
// Count notifications without a renderer. Disposing through IDisposable must reach the InputBase virtual hook.
#endregion

namespace InputLifetimeTests;

public class Should_
{
  public static void Subscribe_Once_Per_Input_And_Dispose_Through_InputBase()
  {
    Subscriptions subscriptions = new(NullLogger<Subscriptions>.Instance);
    RegisterRenderTrigger.TestStore testStore = new();
    testStore.SetState(new RenderReasonTests.ProbeState());
    using ProbeInput<long> secondProbeInput = new() { Subscriptions = subscriptions, Store = testStore };
    ProbeInput<int> firstProbeInput = new() { Subscriptions = subscriptions, Store = testStore };
    using (firstProbeInput)
    {
      firstProbeInput.Id.ShouldNotBe(secondProbeInput.Id);
      firstProbeInput.Read();
      firstProbeInput.Read();
      secondProbeInput.Read();
      subscriptions.ReRenderSubscribers<RenderReasonTests.ProbeState>();
      firstProbeInput.Notifications.ShouldBe(1);
      secondProbeInput.Notifications.ShouldBe(1);
    }

    subscriptions.ReRenderSubscribers<RenderReasonTests.ProbeState>();
    firstProbeInput.Disposed.ShouldBeTrue();
    firstProbeInput.Notifications.ShouldBe(1);
    secondProbeInput.Notifications.ShouldBe(2);
  }
}

[NotTest]
public sealed class ProbeInput<T> : TimeWarpStateInputComponent<T>, ITimeWarpStateComponent
{
  public int Notifications { get; private set; }

  public bool Disposed { get; private set; }

  protected override void Dispose(bool disposing)
  {
    Disposed = disposing;
    base.Dispose(disposing);
  }

  public void Read() => GetState<RenderReasonTests.ProbeState>();

  void ITimeWarpStateComponent.ReRender() => Notifications++;

  protected override bool TryParseValueFromString(
    string? value, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result, [System.Diagnostics.CodeAnalysis.NotNullWhen(false)] out string? validationErrorMessage) =>
    throw new NotSupportedException();
}
