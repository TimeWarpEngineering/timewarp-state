#region Purpose
// Pipeline behavior that publishes a PostPipelineNotification after each request completes.
#endregion

#region Design
// Registered at order 510. Awaits next() first, then publishes the request and response through
// IPublisher<ClientPipeline>; an exception from next() skips the notification.
#endregion

namespace Test.App.Client.Pipeline.NotificationPostProcessor;

internal class PostPipelineNotificationRequestPostProcessor<TRequest, TResponse>
(
  ILogger<PostPipelineNotificationRequestPostProcessor<TRequest, TResponse>> logger,
  IPublisher<ClientPipeline> Publisher
) :
  IPipelineBehavior<TRequest, TResponse>
  where TRequest : notnull
{
  private readonly ILogger Logger = logger;

  public async ValueTask<TResponse> Handle(TRequest request, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)
  {
    TResponse response = await next(request, cancellationToken);

    var postPipelineNotification = new PostPipelineNotification
    {
      Request = request,
      Response = response
    };

    Logger.LogDebug(nameof(PostPipelineNotificationRequestPostProcessor<TRequest, TResponse>));
    try
    {
      await Publisher.Publish(postPipelineNotification, cancellationToken);
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "Could not publish the post-pipeline notification");
    }
    return response;
  }
}
