#region Purpose
// Run the generated client pipeline and inspect unsupported startup calls in the browser.
#endregion

#region Design
// The explicit mediator map remains until its generator emits closed factories.
// Each engine creates one scoped store and invokes the state factory per transient request.
#endregion

[assembly: MediatorScope(typeof(ClientPipeline))]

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
  private readonly IStore store;
  private readonly Func<IServiceProvider, object> createCounters;
  private readonly Sender_ClientPipeline sender_ClientPipeline;
  private readonly Publisher_ClientPipeline publisher_ClientPipeline;
  public Counters CurrentCounters => store.GetState<Counters>();

  public Engine()
  {
    sender_ClientPipeline = new(this);
    publisher_ClientPipeline = new(this);
    services[typeof(IPublisher<ClientPipeline>)] = publisher_ClientPipeline;
    IServiceCollection serviceCollection = new ServiceCollection().AddGeneratedTimeWarpState(Probe.GeneratedStateRegistration.Register);
    createCounters = serviceCollection.Single(serviceDescriptor => serviceDescriptor.ServiceType == typeof(Counters)).ImplementationFactory!;
    store = (IStore)serviceCollection.Single(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IStore)).ImplementationFactory!(this);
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
      new StateInitializationPreProcessor<T, Unit>(store);
    services[typeof(StateTransactionBehavior<T, Unit>)] =
      new StateTransactionBehavior<T, Unit>(
        store, publisher_ClientPipeline, new TimeWarpStateOptions(new ServiceCollection()) { RethrowHandlerExceptions = true });
  }

  public object? GetService(Type type) => type == typeof(Counters) ? createCounters(this) : services.GetValueOrDefault(type);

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
    return Check("registration", () => new ServiceCollection().AddGeneratedTimeWarpState(Probe.GeneratedStateRegistration.Register))
      + Check("catalog", () => new ServiceCollection().AddGeneratedActionCatalog([]))
      + Check("manifest", () => StateManifest.FromAssembly(typeof(Counters).Assembly))
      + Check("activation", () =>
      {
        ServiceCollection serviceCollection = new();
        serviceCollection.AddGeneratedMediator<ClientPipeline>();
        using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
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
