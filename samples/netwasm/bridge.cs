#region Purpose
// Exercise the generated client pipeline with stock dependency injection.
#endregion

[assembly: MediatorScope(typeof(ClientPipeline))]

public sealed class Counters : State<Counters>
{
  public int Left;
  public int Right;
  public override void Initialize() { }
  public sealed class Reset : IAction;
  public sealed class ResetHandler(IStore store) : ActionHandler<Reset>
  {
    public override ValueTask Handle(Reset request, CancellationToken cancellationToken)
    {
      store.Reset();
      return default;
    }
  }
  public sealed class Increment : IAction;
  public sealed class Save(bool fail) : IAction { public bool Fail => fail; }
  public sealed class IncrementHandler(IStore store) : ActionHandler<Increment>
  {
    public override ValueTask Handle(Increment request, CancellationToken cancellationToken)
    {
      store.GetState<Counters>().Left++;
      return default;
    }
  }
  public sealed class SaveHandler(IStore store) : ActionHandler<Save>
  {
    public override async ValueTask Handle(Save request, CancellationToken cancellationToken)
    {
      Counters counters = store.GetState<Counters>();
      await Task.Delay(20, cancellationToken);
      counters.Right++;
      if (request.Fail) throw new InvalidOperationException("rejected");
    }
  }
}

internal sealed class Dispatch : IDisposable
{
  private readonly ServiceProvider ServiceProvider;
  private readonly ISender<ClientPipeline> Sender;
  private readonly IStore Store;
  public StateSignals StateSignals { get; }

  public Dispatch()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddTimeWarpStateNetWasm(Probe.GeneratedStateRegistration.Register,
      timeWarpStateOptions => timeWarpStateOptions.RethrowHandlerExceptions = true);
    serviceCollection.AddGeneratedMediator<ClientPipeline>();
    ServiceProvider = serviceCollection.BuildServiceProvider();
    Sender = ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
    Store = ServiceProvider.GetRequiredService<IStore>();
    StateSignals = ServiceProvider.GetRequiredService<StateSignals>();
  }

#if DIAGNOSTICS
  public static string Diagnostics()
  {
    new ServiceCollection().AddGeneratedActionCatalog([]);
    _ = StateManifest.FromAssembly(typeof(Counters).Assembly);
    return "Registration, activation, catalog and manifest OK";
  }
#endif

  public void Dispose() => ServiceProvider.Dispose();

  public async Task<string> Run(Operation operation)
  {
    Counters beforeCounters = Store.GetState<Counters>();
    try
    {
      if (operation == Operation.Reset)
      {
        await Sender.Send(new Counters.Reset());
        return "Store reset";
      }
      if (operation == Operation.Increment) await Sender.Send(new Counters.Increment());
      else if (operation == Operation.Cancel)
      {
        using CancellationTokenSource cancellationTokenSource = new();
        var pending = Sender.Send(new Counters.Save(false), cancellationTokenSource.Token);
        cancellationTokenSource.Cancel();
        await pending;
        return "Cancellation failed";
      }
      else if (operation == Operation.Concurrent)
      {
        var pending = Sender.Send(new Counters.Save(true));
        await Sender.Send(new Counters.Increment());
        await pending;
        return "Rejection failed";
      }
      else await Sender.Send(new Counters.Save(operation == Operation.Reject));
    }
    catch (OperationCanceledException) when (operation == Operation.Cancel)
    {
      return ReferenceEquals(beforeCounters, Store.GetState<Counters>()) ? "Cancellation verified" : "Cancellation failed";
    }
    catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message == "rejected")
    {
      Counters liveCounters = Store.GetState<Counters>();
      if (operation == Operation.Concurrent)
        return liveCounters.Left == beforeCounters.Left + 1 && liveCounters.Right == beforeCounters.Right
          ? "Concurrent commit preserved" : "Concurrent check failed";
      return ReferenceEquals(beforeCounters, liveCounters) ? "Rollback verified" : "Rollback failed";
    }
    return !ReferenceEquals(beforeCounters, Store.GetState<Counters>()) ? "Clone committed" : "Clone check failed";
  }
}
