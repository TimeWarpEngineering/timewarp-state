#region Purpose
// Central list of logging EventIds used across TimeWarp.State.
#endregion

#region Design
// One internal static class grouped by area (Store, JavaScript interop, Subscriptions, behaviors, component), with
// numeric ranges per area so log filtering by EventId stays stable.

// Store - TimeWarp State Specific
// Features - Normal
// JavascriptInterop
// JsonRequestHandler
// Subscriptions - TimeWarp State Specific
// Routing
// Pipeline - Middleware
// StateTransaction
// RenderSubscriptions
// SetParametersAsync begin
// SetParametersAsync end
// State Change Subscriptions
// State Change Subscriptions End
// StateInitializationPreProcessor
#endregion

namespace TimeWarp.State;

internal static class EventIds
{
  public static readonly EventId Store_ConstructingEventId = new(100, "Store_Constructing");
  public static readonly EventId Store_InitializingEventId = new(101, "Store_Initializing");
  public static readonly EventId Store_GetStateEventId = new(102, "Store_GetState");
  public static readonly EventId Store_CreateStateEventId = new(103, "Store_CreateState");
  public static readonly EventId Store_SetStateEventId = new(104, "Store_SetState");
  public static readonly EventId Store_RemoveStateEventId = new (105, "Store_RemoveState");

  public static readonly EventId JsonRequestHandler_InitializingEventId = new(200, "JsonRequestHandler_Initializing");
  public static readonly EventId JsonRequestReceivedEventId = new(201, "JsonRequestReceived");
  public static readonly EventId JsonRequestHandledEventId = new(202, "JsonRequestReceived");
  public static readonly EventId JsonRequestOfInvalidTypeEventId = new(203, "JsonRequestOfInvalidType");
  public static readonly EventId JsonRequestInvalidPayloadEventId = new(204, "JsonRequestInvalidPayload");
  
  public static readonly EventId Subscriptions_InitializingEventId = new(300, "Subscriptions_Initializing");
  public static readonly EventId Subscriptions_AddingEventId = new(301, "Subscriptions_Adding");
  public static readonly EventId Subscriptions_RemovingComponentSubscriptionsEventId = new(302, "Subscriptions_RemovingComponentSubscriptions");
  public static readonly EventId Subscriptions_ReRenderingSubscribersEventId = new(303, "Subscriptions_ReRenderingSubscribers");
  public static readonly EventId Subscriptions_RemoveSubscriptionEventId = new(304, "Subscriptions_RemoveSubscription");
  
  public static readonly EventId StateTransactionBehavior_ConstructingEventId = new(400, "StateTransactionBehavior_Constructing");
  public static readonly EventId StateTransactionBehavior_CloningEventId = new(401, "StateTransactionBehavior_Cloning");
  public static readonly EventId StateTransactionBehavior_IgnoringEventId = new(402, "StateTransactionBehavior_Ignoring");
  public static readonly EventId StateTransactionBehavior_ExceptionEventId = new(403, "StateTransactionBehavior_Exception");
  public static readonly EventId StateTransactionBehavior_RestoringEventId = new(404, "StateTransactionBehavior_Restoring");
  public static readonly EventId StateTransactionBehavior_ConcurrentAdvanceEventId = new(405, "StateTransactionBehavior_ConcurrentAdvance");

  public static readonly EventId RenderSubscriptionsPostProcessor_ConstructingEventId = new(600, "RenderSubscriptionsPostProcessor_Constructing");
  public static readonly EventId RenderSubscriptionsPostProcessor_BeginEventId = new(601, "RenderSubscriptionsPostProcessor_Begin");
  public static readonly EventId RenderSubscriptionsPostProcessor_EndEventId = new(602, "RenderSubscriptionsPostProcessor_End");
  public static readonly EventId RenderSubscriptionsPostProcessor_ExceptionEventId = new(603, "RenderSubscriptionsPostProcessor_Exception");
  public static readonly EventId RenderSubscriptionsPostProcessor_SkippedReRenderEventId = new(604, "RenderSubscriptionsPostProcessor_SkippedReRender");
  
  #region TimeWarpStateComponent
  public static readonly EventId TimeWarpStateComponent_ConstructedEventId = new(700, "TimeWarpStateComponent_Constructed");
  public static readonly EventId TimeWarpStateComponent_CheckComplexParameterEventId = new(701, "TimeWarpStateComponent_CheckComplexParameter");
  public static readonly EventId TimeWarpStateComponent_ComplexParameterChangedEventId = new(702, "TimeWarpStateComponent_ComplexParameterChanged");
  public static readonly EventId TimeWarpStateComponent_ParameterChangedEventId = new(703, "TimeWarpStateComponent_ParameterChanged");
  public static readonly EventId TimeWarpStateComponent_ShouldReRenderEventId = new(704, "TimeWarpStateComponent_ShouldReRender");
  public static readonly EventId TimeWarpStateComponent_ShouldRenderEventId = new(705, "TimeWarpStateComponent_Disposing");
  public static readonly EventId TimeWarpStateComponent_OnAfterRenderEventId = new(706, "TimeWarpStateComponent_OnAfterRender");
  public static readonly EventId TimeWarpStateComponent_DisposingEventId = new(707, "TimeWarpStateComponent_Disposing");
  #endregion
  
  public static readonly EventId StateInitializationPreProcessor_WaitingEventId = new(800, "StateInitializationPreProcessor_Waiting");
  public static readonly EventId StateInitializationPreProcessor_CompletedEventId = new(801, "StateInitializationPreProcessor_Completed");

}
