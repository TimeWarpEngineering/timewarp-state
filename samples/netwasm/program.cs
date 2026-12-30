#region Purpose
// Compare the binding reads of two signal strategies on the same dispatch.
#endregion

#region Design
// Publish both views after the pipeline settles. The control build uses the same UI and no State sources.
#endregion

using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;
using NetWasm.UI.Browser;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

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

internal sealed class Engine
{
  public Counters Current { get; private set; } = new();

  public async Task<string> Run(int action)
  {
    Counters next = new() { Left = Current.Left, Right = Current.Right };
    if (action == 0) next.Left++;
    else
    {
      await Task.Delay(20);
      next.Right++;
      if (action == 2) return "Rollback verified";
    }
    Current = next;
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
  private readonly Engine engine = new();
  private readonly Signal<string> status = new("Ready");
  private readonly Signal<int> left = new(0);
  private readonly Signal<int> right = new(0);
  private readonly Signal<Counters> whole;
  private bool busy;

  public Dashboard() => whole = new(engine.Current);

  protected override Node Build() => Div(
    H1("State and signals"),
#if DIAGNOSTICS
    P(StartupChecks.Run()),
#endif
    P("Each panel counts evaluations of its reactive text binding."),
    Button("Increment", OnClick(() => Run(0))),
    Button("Save async", OnClick(() => Run(1))),
    Button("Reject save", OnClick(() => Run(2))),
    P(Text(() => status.Value)),
    H2("One signal per state"),
    Section(new LeftPanel(() => whole.Value.Left).Render(), new RightPanel(() => whole.Value.Right).Render()),
    H2("One signal per property"),
    Section(new LeftPanel(() => left.Value).Render(), new RightPanel(() => right.Value).Render()));

  private async void Run(int action)
  {
    if (busy) return;
    busy = true;
    status.Value = "Dispatching…";
    try
    {
      status.Value = await engine.Run(action);
      Counters current = engine.Current;
      Scheduler.Batch(() =>
      {
        whole.Value = current;
        left.Value = current.Left;
        right.Value = current.Right;
      });
    }
    catch (Exception e) { status.Value = $"Failed: {e.Message}"; }
    finally { busy = false; }
  }
}
