#region Purpose
// Exercise load, transaction and save together in the real client pipeline.
#endregion

#region Design
// Replace only browser storage. A pending read exposes the first-dispatch race without sleeping.
#endregion

namespace PersistenceTests;

public class Persistence_Should
{
  private static readonly string Key = typeof(PurpleState).FullName!;

  public async Task Keep_An_Increment_While_Reloading()
  {
    using BrowserStorage browserStorage = new();
    await browserStorage.Store.WaitForInitializationAsync<PurpleState>();
    PurpleState purpleState = browserStorage.Store.GetState<PurpleState>();
    TaskCompletionSource<string?> readTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    browserStorage.PendingRead = readTaskCompletionSource.Task;
    Task reload = purpleState.Load();
    reload.IsCompleted.ShouldBeFalse();
    await browserStorage.Increment();
    readTaskCompletionSource.SetResult(browserStorage.Serialize(purpleState));
    await reload;
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(2);
    using JsonDocument jsonDocument = JsonDocument.Parse(browserStorage.Items[Key]);
    jsonDocument.RootElement.GetProperty("count").GetInt32().ShouldBe(2);
  }

  public async Task Keep_Saving_After_A_Failed_Reload()
  {
    using BrowserStorage browserStorage = new();
    await browserStorage.Store.WaitForInitializationAsync<PurpleState>();
    browserStorage.Unavailable = true;
    await browserStorage.Store.GetState<PurpleState>().Load();
    browserStorage.Unavailable = false;
    await browserStorage.Increment();
    browserStorage.Writes.ShouldBe([Key]);
  }

  public async Task Wait_For_The_First_Load_Before_Cloning()
  {
    using BrowserStorage browserStorage = new();
    TaskCompletionSource<string?> readTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    browserStorage.PendingRead = readTaskCompletionSource.Task;
    Task action = browserStorage.Increment();
    action.IsCompleted.ShouldBeFalse();
    browserStorage.Writes.ShouldBeEmpty();
    readTaskCompletionSource.SetResult(browserStorage.Serialize(new PurpleState(Guid.NewGuid(), 40)));
    await action;
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(41);
    browserStorage.Store.GetPreviousState<PurpleState>()!.Count.ShouldBe(40);
  }

  public async Task Cancel_The_First_Action_When_Removed_During_Load()
  {
    using BrowserStorage browserStorage = new();
    TaskCompletionSource<string?> readTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    browserStorage.PendingRead = readTaskCompletionSource.Task;
    Task action = browserStorage.Increment();
    action.IsCompleted.ShouldBeFalse();
    browserStorage.Store.RemoveState<PurpleState>();
    browserStorage.PendingRead = null;
    await browserStorage.Store.WaitForInitializationAsync<PurpleState>();
    readTaskCompletionSource.SetResult(browserStorage.Serialize(new PurpleState(Guid.NewGuid(), 40)));
    await Should.ThrowAsync<OperationCanceledException>(() => action);
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(1);
    browserStorage.Writes.ShouldBeEmpty();
  }

  public async Task Preserve_Unreadable_Text_Before_The_First_Successful_Save()
  {
    using BrowserStorage browserStorage = new();
    browserStorage.Items[Key] = "{bad";
    browserStorage.Full = true;
    await browserStorage.Increment();
    browserStorage.Items[Key].ShouldBe("{bad");
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(2);
    browserStorage.Full = false;
    await browserStorage.Increment();
    await browserStorage.Increment();
    browserStorage.Writes.ShouldBe([Key + ".unreadable", Key, Key]);
    browserStorage.Items[Key + ".unreadable"].ShouldBe("{bad");
    browserStorage.Store.RemoveState<PurpleState>();
    await browserStorage.Store.WaitForInitializationAsync<PurpleState>();
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(4);
  }

  public async Task Skip_Writes_After_An_Unavailable_Read_And_Retry_On_Recreation()
  {
    using BrowserStorage browserStorage = new();
    browserStorage.Unavailable = true;
    await browserStorage.Increment();
    browserStorage.Unavailable = false;
    await browserStorage.Increment();
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(3);
    browserStorage.Writes.ShouldBeEmpty();
    browserStorage.Store.RemoveState<PurpleState>();
    await browserStorage.Increment();
    browserStorage.Writes.ShouldBe([Key]);
  }

  public async Task Keep_Completed_Changes_When_The_Write_Throws()
  {
    using BrowserStorage browserStorage = new() { Full = true };
    await browserStorage.Increment();
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(2);
    browserStorage.Full = false;
    await browserStorage.Increment();
    browserStorage.Store.GetState<PurpleState>().Count.ShouldBe(3);
    browserStorage.Writes.ShouldBe([Key]);
  }

  [NotTest]
  private sealed class BrowserStorage : IDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    public readonly Dictionary<string, string> Items = new();
    public readonly List<string> Writes = [];
    public Task<string?>? PendingRead { get; set; }
    public bool Unavailable { get; set; }
    public bool Full { get; set; }
    public IStore Store => ServiceProvider.GetRequiredService<IStore>();

    public BrowserStorage()
    {
      ILocalStorageService localStorageService = A.Fake<ILocalStorageService>();
      A.CallTo(() => localStorageService.GetItemAsStringAsync(A<string>._, A<CancellationToken>._))
        .ReturnsLazily((string key, CancellationToken _) =>
        {
          if (Unavailable) throw new InvalidOperationException("Prerender");
          return PendingRead is null ? new ValueTask<string?>(Items.GetValueOrDefault(key)) : new ValueTask<string?>(PendingRead);
        });
      A.CallTo(() => localStorageService.SetItemAsStringAsync(A<string>._, A<string>._, A<CancellationToken>._))
        .ReturnsLazily((string key, string value, CancellationToken _) =>
        {
          if (Full) throw new InvalidOperationException("Quota exceeded");
          Writes.Add(key);
          Items[key] = value;
          return ValueTask.CompletedTask;
        });
      ServiceCollection serviceCollection = new();
      Test.App.Client.Program.ConfigureServices(serviceCollection);
      serviceCollection.AddSingleton(localStorageService);
      serviceCollection.AddSingleton(A.Fake<ISessionStorageService>());
      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public string Serialize(PurpleState purpleState) =>
      JsonSerializer.Serialize(purpleState, ServiceProvider.GetRequiredService<TimeWarpStateOptions>().JsonSerializerOptions);

    public async Task Increment() =>
      await ServiceProvider.GetRequiredService<ISender<ClientPipeline>>().Send(new PurpleState.IncrementCountActionSet.Action { Amount = 1 });

    public void Dispose() => ServiceProvider.Dispose();
  }
}
