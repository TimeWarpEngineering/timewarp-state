#region Purpose
// Compare the binding reads of two signal strategies on the same dispatch.
#endregion

#region Design
// Publish both views after the pipeline settles. The control build uses the same UI and no State sources.
#endregion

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
  public Counters CurrentCounters { get; private set; } = new();

  public async Task<string> Run(int action)
  {
    Counters next = new() { Left = CurrentCounters.Left, Right = CurrentCounters.Right };
    if (action == 0) next.Left++;
    else
    {
      await Task.Delay(20);
      next.Right++;
      if (action == 2) return "Rollback verified";
    }
    CurrentCounters = next;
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
  private readonly Signal<string> statusSignal = new("Ready");
  private readonly Signal<int> leftSignal = new(0);
  private readonly Signal<int> rightSignal = new(0);
  private readonly Signal<Counters> wholeSignal;
  private bool busy;

  public Dashboard() => wholeSignal = new(engine.CurrentCounters);

  protected override Node Build() => Div(
    H1("State and signals"),
#if DIAGNOSTICS
    P(StartupChecks.Run()),
#endif
    P("Each panel counts evaluations of its reactive text binding."),
    Button("Increment", OnClick(() => Run(0))),
    Button("Save async", OnClick(() => Run(1))),
    Button("Reject save", OnClick(() => Run(2))),
    P(Text(() => statusSignal.Value)),
    H2("One signal per state"),
    Section(new LeftPanel(() => wholeSignal.Value.Left).Render(), new RightPanel(() => wholeSignal.Value.Right).Render()),
    H2("One signal per property"),
    Section(new LeftPanel(() => leftSignal.Value).Render(), new RightPanel(() => rightSignal.Value).Render()));

  private async void Run(int action)
  {
    if (busy) return;
    busy = true;
    statusSignal.Value = "Dispatching…";
    try
    {
      statusSignal.Value = await engine.Run(action);
      Counters currentCounters = engine.CurrentCounters;
      Scheduler.Batch(() =>
      {
        wholeSignal.Value = currentCounters;
        leftSignal.Value = currentCounters.Left;
        rightSignal.Value = currentCounters.Right;
      });
    }
    catch (Exception exception) { statusSignal.Value = $"Failed: {exception.Message}"; }
    finally { busy = false; }
  }
}
