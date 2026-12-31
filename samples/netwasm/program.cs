#region Purpose
// Compare the binding reads of whole-state and property selectors on the same dispatch.
#endregion

#region Design
// Both views share one backing signal. The control build uses the same UI and no State sources.
#endregion

using static NetWasm.UI.Html;

internal enum Operation { Increment, Save, Reject, Cancel, Concurrent, Reset }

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
    if (operation == Operation.Reset)
    {
      CountersSignal.Value = new();
      return "Store reset";
    }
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
#if DIAGNOSTICS
  private bool ThrowOnRefresh;
  private bool BindingFailed;
#endif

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
#if DIAGNOSTICS
    Computed<int> faultComputed = Select(counters =>
    {
      if (!ThrowOnRefresh) return counters.Left;
      BindingFailed = true;
      throw new InvalidOperationException("Diagnostic binding failure");
    });
#endif
    return Div(
      H1("State and signals"),
#if DIAGNOSTICS
      P(Dispatch.Diagnostics()),
      P(Text(() => $"Diagnostic selector · {faultComputed.Value}")),
      Button("Test binding failure", OnClick(() =>
      {
        ThrowOnRefresh = true;
        Run(Operation.Reject);
      })),
#endif
      P("Each panel counts evaluations of its reactive text binding."),
      Button("Increment", OnClick(() => Run(Operation.Increment))),
      Button("Save async", OnClick(() => Run(Operation.Save))),
      Button("Reject save", OnClick(() => Run(Operation.Reject))),
      Button("Cancel save", OnClick(() => Run(Operation.Cancel))),
      Button("Concurrent", OnClick(() => Run(Operation.Concurrent))),
      Button("Reset", OnClick(() => Run(Operation.Reset))),
      Button("Unmount probe", OnClick(() => MountedSignal.Value = false)),
      P(Text(() => StatusSignal.Value)),
      H2("Whole-state selector"),
      Section(new LeftPanel(() => wholeComputed.Value.Left).Render(), new RightPanel(() => wholeComputed.Value.Right).Render()),
      H2("Property selectors"),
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
#if DIAGNOSTICS
      if (BindingFailed) status += " · Binding failed";
#endif
      if (!MountedSignal.Value)
        status += reads == ProbeReads && reads > 0 ? " · Probe disposed" : " · Disposal failed";
      StatusSignal.Value = status;
    }
    catch (Exception exception) { StatusSignal.Value = $"Failed: {exception.Message}"; }
    finally
    {
#if DIAGNOSTICS
      ThrowOnRefresh = BindingFailed = false;
#endif
      Busy = false;
    }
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
