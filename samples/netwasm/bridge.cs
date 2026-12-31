#region Purpose
// Run the generated client pipeline and inspect unsupported startup calls in the browser.
#endregion

#region Design
// Keep registry and activation substitutions local to this single-threaded experiment.
// Both registries update on the browser thread at startup. Each mounted app owns one scope.
#endregion

internal static class ImmutableInterlocked
{
  public static void Update<T, TArg>(ref T target, Func<T, TArg, T> update, TArg argument)
    => target = update(target, argument);
}

public sealed class Counters : State<Counters>
{
  public int Left;
  public int Right;
  public override void Initialize() { }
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
      await Task.Delay(20, cancellationToken);
      store.GetState<Counters>().Right++;
      if (request.Fail) throw new InvalidOperationException("rejected");
    }
  }
}

internal sealed class Engine : IServiceProvider
{
  private readonly Dictionary<Type, object> services = new();
  private readonly Store store;
  private readonly Sender_ClientPipeline sender_ClientPipeline;
  private readonly Publisher_ClientPipeline publisher_ClientPipeline;
  public Counters CurrentCounters => store.GetState<Counters>();

  public Engine()
  {
    sender_ClientPipeline = new(this);
    publisher_ClientPipeline = new(this);
    store = new(NullLogger<Store>.Instance, this, publisher_ClientPipeline);
    services[typeof(ISender<ClientPipeline>)] = sender_ClientPipeline;
    Register<Counters.Increment>();
    Register<Counters.Save>();
    services[typeof(Counters.IncrementHandler)] = new Counters.IncrementHandler(store);
    services[typeof(Counters.SaveHandler)] = new Counters.SaveHandler(store);
    services[typeof(Sender_ClientPipeline.Chain_global__Counters_Increment)] =
      new Sender_ClientPipeline.Chain_global__Counters_Increment(this);
    services[typeof(Sender_ClientPipeline.Chain_global__Counters_Save)] =
      new Sender_ClientPipeline.Chain_global__Counters_Save(this);
  }

  private void Register<T>() where T : IAction
  {
    services[typeof(StateInitializationPreProcessor<T, Unit>)] =
      new StateInitializationPreProcessor<T, Unit>(store, NullLogger<StateInitializationPreProcessor<T, Unit>>.Instance);
    services[typeof(StateTransactionBehavior<T, Unit>)] =
      new StateTransactionBehavior<T, Unit>(NullLogger<StateTransactionBehavior<T, Unit>>.Instance,
        store, publisher_ClientPipeline, new TimeWarpStateOptions(new ServiceCollection()) { RethrowHandlerExceptions = true });
  }

  public object? GetService(Type type) => type == typeof(Counters) ? new Counters() : services.GetValueOrDefault(type);

  public async Task<string> Run(int action)
  {
    Counters beforeCounters = CurrentCounters;
    try
    {
      if (action == 0) await sender_ClientPipeline.Send(new Counters.Increment());
      else await sender_ClientPipeline.Send(new Counters.Save(action == 2));
    }
    catch (InvalidOperationException invalidOperationException) when (action == 2 && invalidOperationException.Message == "rejected")
    {
      return ReferenceEquals(beforeCounters, CurrentCounters) ? "Rollback verified" : "Rollback failed";
    }
    return action != 2 && beforeCounters.Guid != CurrentCounters.Guid && ReferenceEquals(beforeCounters, store.GetPreviousState<Counters>())
      ? "Clone committed" : "Clone check failed";
  }
}

#if DIAGNOSTICS
internal static class StartupChecks
{
  public static string Run()
  {
    Assembly assembly = typeof(Counters).Assembly;
    return Check("default", () => new ServiceCollection().AddTimeWarpState())
      + Check("explicit", () => new ServiceCollection().AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = [assembly]))
      + Check("catalog", () => new ServiceCollection().AddActionCatalog(assembly))
      + Check("manifest", () => StateManifest.FromAssembly(assembly))
      + Check("activation", () =>
      {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddGeneratedMediator<ClientPipeline>();
        using var serviceProvider = serviceCollection.BuildServiceProvider();
        serviceProvider.GetRequiredService<ISender<ClientPipeline>>();
      });
  }

  private static string Check(string name, Action check)
  {
    try { check(); return name + " OK. "; }
    catch (Exception exception) { return name + " " + exception.GetType().Name + " " + exception.Message + ". "; }
  }
}
#endif
