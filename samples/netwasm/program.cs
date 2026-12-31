#region Purpose
// Compare the binding reads of two signal strategies on the same dispatch.
#endregion

#region Design
// Publish both views after the pipeline settles. The control build uses the same UI and no State sources.
#endregion

using static NetWasm.UI.Html;

internal enum Operation { Increment, Save, Reject, Cancel, Concurrent }

public static partial class Program
{
  [JSExport("start")]
  public static void Start() => BrowserApp.Start(new Dashboard());
}

#if BASELINE
internal sealed class Counters
{
  public int Left;
  public int Right;
}

internal sealed class Dispatch
{
  private readonly Signal<Counters> CountersSignal = new(new());
  private Counters CurrentCounters => CountersSignal.Peek();
  public Computed<T> Select<T>(Func<Counters, T> selector) => new(() => selector(CountersSignal.Value));

  public async Task<string> Run(Operation operation)
  {
    Counters next = new() { Left = CurrentCounters.Left, Right = CurrentCounters.Right };
    if (operation == Operation.Cancel) return "Cancellation verified";
    if (operation == Operation.Increment || operation == Operation.Concurrent) next.Left++;
    else
    {
      await Task.Delay(20);
      next.Right++;
      if (operation == Operation.Reject) return "Rollback verified";
    }
    CountersSignal.Value = next;
    if (operation == Operation.Concurrent) return "Concurrent commit preserved";
    return "Clone committed";
  }
}
#endif

internal sealed class LeftPanel(Func<int> read) : Component
{
  private int reads;
  protected override Node Build() => Div("Increments", Strong(Text(() => $"{read()} · reads {++reads}")));
}

internal sealed class RightPanel(Func<int> read) : Component
{
  private int reads;
  protected override Node Build() => Div("Async saves", Strong(Text(() => $"{read()} · reads {++reads}")));
}

internal sealed class Dashboard : Component
{
  private readonly Dispatch Dispatch = new();
  private readonly Signal<string> StatusSignal = new("Ready");
  private readonly Signal<bool> MountedSignal = new(true);
  private int ProbeReads;
  private bool Busy;

  private Computed<T> Select<T>(Func<Counters, T> selector) =>
#if BASELINE
    Dispatch.Select(selector);
#else
    Dispatch.StateSignals.Select(selector);
#endif

  protected override Node Build()
  {
#if !BASELINE
    OnCleanup(Dispatch.Dispose);
#endif
    Computed<Counters> wholeComputed = Select(counters => counters);
    Computed<int> leftComputed = Select(counters => counters.Left);
    Computed<int> rightComputed = Select(counters => counters.Right);
    return Div(
      H1("State and signals"),
#if DIAGNOSTICS
      P(Dispatch.Diagnostics()),
#endif
      P("Each panel counts evaluations of its reactive text binding."),
      Button("Increment", OnClick(() => Run(Operation.Increment))),
      Button("Save async", OnClick(() => Run(Operation.Save))),
      Button("Reject save", OnClick(() => Run(Operation.Reject))),
      Button("Cancel save", OnClick(() => Run(Operation.Cancel))),
      Button("Concurrent", OnClick(() => Run(Operation.Concurrent))),
      Button("Unmount probe", OnClick(() => MountedSignal.Value = false)),
      P(Text(() => StatusSignal.Value)),
      H2("One signal per state"),
      Section(new LeftPanel(() => wholeComputed.Value.Left).Render(), new RightPanel(() => wholeComputed.Value.Right).Render()),
      H2("One signal per property"),
      Section(new LeftPanel(() => leftComputed.Value).Render(), new RightPanel(() => rightComputed.Value).Render()),
      When(() => MountedSignal.Value, () => new ProbePanel(() => Select(counters =>
      {
        ProbeReads++;
        return counters.Left;
      })).Render()));
  }

  private async void Run(Operation operation)
  {
    if (Busy) return;
    Busy = true;
    int reads = ProbeReads;
    StatusSignal.Value = "Dispatching…";
    try
    {
      string status = await Dispatch.Run(operation);
      if (!MountedSignal.Value)
        status += reads == ProbeReads && reads > 0 ? " · Probe disposed" : " · Disposal failed";
      StatusSignal.Value = status;
    }
    catch (Exception exception) { StatusSignal.Value = $"Failed: {exception.Message}"; }
    finally { Busy = false; }
  }
}

internal sealed class ProbePanel(Func<Computed<int>> create) : Component
{
  protected override Node Build()
  {
    Computed<int> probeComputed = create();
    return P(Text(() => $"Mounted probe · {probeComputed.Value} increments"));
  }
}
