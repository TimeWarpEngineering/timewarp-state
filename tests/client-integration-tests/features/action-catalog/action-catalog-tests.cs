#region Purpose
// Enumerates the generated Test.App.Client action catalog and executes entries end to end through the store.
#endregion

#region Design
// Registry_Should and Execute_Should derive from BaseTest, so they use the real DI container and store built by the
// TestingConvention; Catalog_Should builds ActionCatalogEntry values directly. The expected catalog is the two
// [CatalogAction] actions in Test.App.Client (Counter.AddToCount, EventStream.AddEvent).
#endregion

namespace ActionCatalog_;

public class Registry_Should : BaseTest
{
  public Registry_Should(ClientHost clientHost) : base(clientHost) { }

  public void Contain_Only_Opted_In_Actions()
  {
    Test.App.Client.GeneratedActionCatalog.All
      .Select(actionCatalogEntry => actionCatalogEntry.Name)
      .ShouldBe(["Counter.AddToCount", "EventStream.AddEvent"]);
  }

  public void Describe_Entry_Metadata()
  {
    ActionCatalogEntry actionCatalogEntry = Test.App.Client.GeneratedActionCatalog.All.Single(actionCatalogEntry => actionCatalogEntry.Name == "Counter.AddToCount");

    actionCatalogEntry.DisplayName.ShouldBe("Add to Count");
    actionCatalogEntry.Description.ShouldBe("Add an amount to the counter.");
    actionCatalogEntry.Permissions.ShouldBe(["counter.write"]);
    actionCatalogEntry.Visibility.ShouldBe(ActionVisibility.Both);
    actionCatalogEntry.StateType.ShouldBe(typeof(Test.App.Client.Features.Counter.CounterState));
    actionCatalogEntry.ActionType.ShouldBe(typeof(Test.App.Client.Features.Counter.CounterState.AddToCountActionSet.Action));
    actionCatalogEntry.Parameters.Count.ShouldBe(2);
    actionCatalogEntry.Parameters[0].ShouldBe(new ActionCatalogParameter("amount", typeof(int), true, null, """{"type":"integer"}"""));
    actionCatalogEntry.Parameters[1].ShouldBe(new ActionCatalogParameter("multiplier", typeof(int), false, "1", """{"type":"integer"}"""));
    actionCatalogEntry.InputSchema.ShouldBe
    (
      """{"type":"object","properties":{"amount":{"type":"integer"},"multiplier":{"type":"integer"}},"required":["amount"],"additionalProperties":false}"""
    );
  }

  public void Leave_DisplayName_Null_When_Not_Set()
  {
    Test.App.Client.GeneratedActionCatalog.All.Single(actionCatalogEntry => actionCatalogEntry.Name == "EventStream.AddEvent").DisplayName.ShouldBeNull();
  }

  public void Resolve_Through_Di_Across_Assemblies()
  {
    IActionCatalog actionCatalog = ServiceProvider.GetRequiredService<IActionCatalog>();

    actionCatalog.Entries.Select(actionCatalogEntry => actionCatalogEntry.Name).ShouldBe(["Counter.AddToCount", "EventStream.AddEvent"]);
    actionCatalog.Find("EventStream.AddEvent").ShouldNotBeNull().Visibility.ShouldBe(ActionVisibility.Human);
    actionCatalog.Find("Missing.Action").ShouldBeNull();
  }
}

public class Catalog_Should
{
  public void Register_States_And_Catalog_Directly_Across_Assemblies()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton("injected");
    serviceCollection.AddGeneratedTimeWarpState(Test.App.Client.GeneratedStateRegistration.Register);
    serviceCollection.AddGeneratedTimeWarpState(Client.Integration.Tests.GeneratedStateRegistration.Register);
    serviceCollection.AddGeneratedActionCatalog(Test.App.Client.GeneratedActionCatalog.All);

    using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    serviceProvider.GetRequiredService<IActionCatalog>().Entries.Count.ShouldBe(2);
    serviceProvider.GetRequiredService<Test.App.Client.Features.Counter.CounterState>().ShouldNotBeNull();
    InjectedState injectedState = serviceProvider.GetRequiredService<InjectedState>();
    injectedState.Name.ShouldBe("injected");
    InjectedState clonedInjectedState = (InjectedState)StateCloneRegistry.Clone(injectedState);
    clonedInjectedState.ShouldNotBeSameAs(injectedState);
    clonedInjectedState.Name.ShouldBe(injectedState.Name);
    serviceProvider.GetRequiredService<Subscriptions>().ShouldNotBeNull();
  }

  public void Round_Trip_DisplayName_Through_Constructor()
  {
    ActionCatalogEntry actionCatalogEntry = new
    (
      "Credentials.LinkMicrosoft365", "Link a Microsoft 365 account.", [], ActionVisibility.Human, typeof(object), typeof(object), [], "{}",
      static (_, _, _) => Task.CompletedTask,
      displayName: "Link Microsoft 365"
    );
    ActionCatalogEntry withoutLabelActionCatalogEntry = new
    (
      "Credentials.LinkMicrosoft365", "Link a Microsoft 365 account.", [], ActionVisibility.Human, typeof(object), typeof(object), [], "{}",
      static (_, _, _) => Task.CompletedTask
    );

    actionCatalogEntry.DisplayName.ShouldBe("Link Microsoft 365");
    actionCatalogEntry.Name.ShouldBe("Credentials.LinkMicrosoft365");
    withoutLabelActionCatalogEntry.DisplayName.ShouldBeNull();
  }

  public void Throw_On_Duplicate_Names_Across_Sources()
  {
    ActionCatalogEntry actionCatalogEntry = Test.App.Client.GeneratedActionCatalog.All.Single(actionCatalogEntry => actionCatalogEntry.Name == "Counter.AddToCount");
    ActionCatalogEntry secondActionCatalogEntry = Test.App.Client.GeneratedActionCatalog.All.Single(actionCatalogEntry => actionCatalogEntry.Name == "EventStream.AddEvent");
    ActionCatalogEntry duplicateActionCatalogEntry = new
    (
      actionCatalogEntry.Name, "dup", [], ActionVisibility.Both, secondActionCatalogEntry.StateType, secondActionCatalogEntry.ActionType, [], "{}",
      static (_, _, _) => Task.CompletedTask
    );

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => new ActionCatalog([new ActionCatalogSource([actionCatalogEntry]), new ActionCatalogSource([duplicateActionCatalogEntry])])
    );

    invalidOperationException.Message.ShouldContain("Counter.AddToCount");
  }
}

public class Execute_Should : BaseTest
{
  public Execute_Should(ClientHost clientHost) : base(clientHost) { }

  private IActionCatalog ActionCatalog => ServiceProvider.GetRequiredService<IActionCatalog>();

  public async Task Send_Action_Through_Store()
  {
    Test.App.Client.Features.Counter.CounterState counterState = Store.GetState<Test.App.Client.Features.Counter.CounterState>();
    counterState.Initialize(count: 10);

    await ActionCatalog.Find("Counter.AddToCount")!.Execute(Store, [5]);

    Store.GetState<Test.App.Client.Features.Counter.CounterState>().Count.ShouldBe(15);
  }

  public async Task Convert_String_And_Long_Arguments()
  {
    Test.App.Client.Features.Counter.CounterState counterState = Store.GetState<Test.App.Client.Features.Counter.CounterState>();
    counterState.Initialize(count: 0);

    await ActionCatalog.Find("Counter.AddToCount")!.Execute(Store, ["5", 3L]);

    Store.GetState<Test.App.Client.Features.Counter.CounterState>().Count.ShouldBe(15);
  }

  public async Task Pass_Optional_Arguments_When_Given()
  {
    Test.App.Client.Features.Counter.CounterState counterState = Store.GetState<Test.App.Client.Features.Counter.CounterState>();
    counterState.Initialize(count: 0);

    await ActionCatalog.Find("Counter.AddToCount")!.Execute(Store, [5, 3]);

    Store.GetState<Test.App.Client.Features.Counter.CounterState>().Count.ShouldBe(15);
  }

  public async Task Send_String_Argument()
  {
    await ActionCatalog.Find("EventStream.AddEvent")!.Execute(Store, ["from the catalog"]);

    Store.GetState<EventStreamState>().Events.ShouldContain("from the catalog");
  }

  public async Task Reject_Wrong_Argument_Count()
  {
    ArgumentException argumentException =
      await Should.ThrowAsync<ArgumentException>(() => ActionCatalog.Find("Counter.AddToCount")!.Execute(Store, []));

    argumentException.Message.ShouldContain("expects 1 to 2 argument(s) but received 0");
  }

  public async Task Reject_Wrong_Argument_Type()
  {
    ArgumentException argumentException =
      await Should.ThrowAsync<ArgumentException>(() => ActionCatalog.Find("Counter.AddToCount")!.Execute(Store, ["five"]));

    argumentException.Message.ShouldContain("parameter 'amount' expects System.Int32");
  }
}

[TimeWarp.Fixie.NotTest]
public sealed class InjectedState : State<InjectedState>
{
  public InjectedState(string name) => Name = name;
  public string Name { get; set; }
  public override void Initialize() { }
}
