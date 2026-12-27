# MultiTimer System

The MultiTimer System is a feature of TimeWarp.State.Plus that provides a flexible framework for managing multiple timers in your application. This system can be used for various purposes such as implementing timeout functionality, scheduling regular events, auto-save features, or any scenario where you need to track and respond to timed events.

## Features

- Manage multiple timers simultaneously
- Configure each timer independently
- Optionally reset timers on activity
- Publish notifications when timers elapse
- Seamless integration with TimeWarp.State.Plus and dependency injection

## Usage

### Configuration

Configure your timers in your `appsettings.json` file:

```json
{
  "MultiTimerOptions": {
    "Timers": {
      "ActivityWarningTimer": {
        "Duration": 300000,
        "ResetOnActivity": true
      },
      "SessionExpirationTimer": {
        "Duration": 600000,
        "ResetOnActivity": true
      },
      "PeriodicBackupTimer": {
        "Duration": 900000,
        "ResetOnActivity": false
      }
    }
  }
}
```

### Registering Services

Configure timer options in DI and declare the post-processor on the client pipeline. The generated mediator registers notification handlers automatically.

```csharp
services.Configure<MultiTimerOptions>(configuration.GetSection(nameof(MultiTimerOptions)));
```

```csharp
[assembly: MediatorScope(typeof(ClientPipeline))]
[assembly: MediatorBehavior(typeof(MultiTimerPostProcessor<,>), order: 550, Scope = typeof(ClientPipeline))]
```

`ResetTimersOnActivityActionSet.Action` implements `IInternalAction`. The post-processor skips internal actions, so the nested reset send does not recurse.

### Excluding automatic actions from user activity

Every other request counts as activity by default. For an action sent by the warning handler, implement `INonActivityAction` (which extends `IAction`) to skip the timer reset.

```csharp
public sealed partial class SessionState : State<SessionState>
{
    public bool WarningVisible { get; private set; }

    public override void Initialize() => WarningVisible = false;

    public static class ShowWarningActionSet
    {
        public sealed class Action : INonActivityAction;

        public sealed class Handler : StateActionHandler<Action>
        {
            public Handler(IStore store) : base(store) { }

            public override ValueTask Handle(Action action, CancellationToken cancellationToken)
            {
                Store.GetState<SessionState>().WarningVisible = true;
                return ValueTask.CompletedTask;
            }
        }
    }
}
```

When the warning handler sends `SessionState.ShowWarningActionSet.Action` at five minutes, the session still expires at ten minutes unless the user acts. Keep an explicit “Stay signed in” action as a regular `IAction` so it resets both timers.

### Implementing a Notification Handler

Create a handler to respond to timer elapsed events:

```csharp
public class YourTimerElapsedHandler : INotificationHandler<TimerElapsedNotification>
{
    private readonly ILogger<YourTimerElapsedHandler> Logger;

    public YourTimerElapsedHandler(ILogger<YourTimerElapsedHandler> logger)
    {
        Logger = logger;
    }

    public ValueTask Handle(TimerElapsedNotification notification, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Timer {TimerName} has elapsed", notification.TimerName);

        switch (notification.TimerName)
        {
            case "ActivityWarningTimer":
                // Show a warning to the user about impending session expiration
                break;
            case "SessionExpirationTimer":
                // End the user's session
                break;
            case "PeriodicBackupTimer":
                // Perform a periodic backup
                notification.RestartTimer(); // Timers are one-shot. Schedule the next backup.
                break;
        }

        return ValueTask.CompletedTask;
    }
}
```

## How It Works

1. The `TimerState` initializes timers based on the configuration in `MultiTimerOptions`.
2. The `MultiTimerPostProcessor` skips internal actions and `INonActivityAction`. For all other requests it triggers the `ResetTimersOnActivity` ActionSet.
3. The `ResetTimersOnActivityActionSet` resets timers configured to reset on activity.
4. When a timer elapses, a `TimerElapsedNotification` is published.
5. Your notification handler(s) respond to the elapsed timer, performing appropriate actions.

## ActionSets

The system uses ActionSets to manage timer operations:

- `AddTimerActionSet`: Adds a new timer to the `TimerState`.
- `RemoveTimerActionSet`: Removes a timer from the `TimerState`.
- `UpdateTimerActionSet`: Updates an existing timer's configuration.
- `ResetTimersOnActivityActionSet`: Resets timers configured to reset on activity.

To use these ActionSets, you can send actions to the `TimerState`:

```csharp
var TimerState = Store.GetState<TimerState>();
await TimerState.AddTimer("NewTimer", new TimerConfig { Duration = 5000, ResetOnActivity = true });
await TimerState.ResetTimersOnActivity();
```

## Best Practices

- Use descriptive names for your timers to easily identify their purpose.
- Consider the implications of setting `ResetOnActivity` to false for timers that should run on a fixed schedule.
- Implement proper error handling in your notification handlers.
- Use dependency injection to manage the lifecycle of your handlers and services.

## Troubleshooting

- If timers aren't firing, check your configuration to ensure durations are set correctly (in milliseconds).
- Check that your handler implements `INotificationHandler<TimerElapsedNotification>` in an assembly covered by the host's generated mediator.
- Check the logs for any warnings or errors related to timer operations.
