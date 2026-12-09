#region Purpose
// Logging EventIds for TimeWarp.State.Plus features.
#endregion

#region Design
// One internal class grouped by feature, using the 1000+ range so the ids do not collide with core TimeWarp.State
// ids 100 through 801.

// Feature - ActionTracking
// Pipeline - Middleware
// Feature - PersistentStatePostProcessor
// Feature - StateInitializedNotificationHandler
// Feature - PersistenceService
// Feature - MultiTimerPostProcessor
#endregion

namespace TimeWarp.State.Plus;

internal class EventIds
{
  public static readonly EventId ActionTrackingBehavior_StartTrackingEventId = new(1000, "ActionTrackingBehavior_StartTracking");
  public static readonly EventId ActionTrackingBehavior_StartProcessingEventId = new(1001, "ActionTrackingBehavior_StartProcessing");
  public static readonly EventId ActionTrackingBehavior_CompletedProcessingEventId = new(1002, "ActionTrackingBehavior_CompletedProcessing");
  public static readonly EventId ActionTrackingBehavior_CompletedTrackingEventId = new(1003, "ActionTrackingBehavior_CompletedTracking");
  
  public static readonly EventId PersistentStatePostProcessor_StartProcessingEventId = new(1100, "PersistentStatePostProcessor_StartProcessing");
  public static readonly EventId PersistentStatePostProcessor_SaveToSessionStorageEventId = new(1101, "PersistentStatePostProcessor_SaveToSessionStorage");
  public static readonly EventId PersistentStatePostProcessor_SaveToLocalStorageEventId = new(1102, "PersistentStatePostProcessor_SaveToLocalStorage");
  public static readonly EventId PersistentStatePostProcessor_StorageNotRegisteredEventId = new(1103, "PersistentStatePostProcessor_StorageNotRegistered");
  
  public static readonly EventId StateInitializedNotificationHandler_HandlingEventId = new(1200, "StateInitializedNotificationHandler_Handling");
  public static readonly EventId StateInitializedNotificationHandler_LoadActionSetNotFoundEventId = new(1201, "StateInitializedNotificationHandler_LoadActionSetNotFound");
  
  public static readonly EventId PersistenceService_LoadStateEventId = new(1300, "PersistenceService_LoadState");
  public static readonly EventId PersistenceService_LoadState_SerializedStateEventId = new(1301, "PersistenceService_LoadState_SerializedState");
  public static readonly EventId PersistenceService_LoadState_DeserializationErrorEventId = new(1302, "PersistenceService_LoadState_DeserializationError");
  public static readonly EventId PersistenceService_StorageNotRegisteredEventId = new(1303, "PersistenceService_StorageNotRegistered");
  
  public static readonly EventId MultiTimerPostProcessor_TimerStartedEventId = new(1400, "MultiTimerPostProcessor_TimerStarted");
  public static readonly EventId MultiTimerPostProcessor_TimerElapsedEventId = new(1401, "MultiTimerPostProcessor_TimerElapsed");
  public static readonly EventId MultiTimerPostProcessor_TimerRestartedEventId = new(1402, "MultiTimerPostProcessor_TimerRestarted");
  public static readonly EventId MultiTimerPostProcessor_TimerRestartAttemptFailedEventId = new(1403, "MultiTimerPostProcessor_TimerRestartAttemptFailed");
  public static readonly EventId MultiTimerPostProcessor_TimerElapsedFailedEventId = new(1405, "MultiTimerPostProcessor_TimerElapsedFailed");
  public static readonly EventId MultiTimerPostProcessor_ProcessingRequestEventId = new(1404, "MultiTimerPostProcessor_ProcessingRequest");
}
