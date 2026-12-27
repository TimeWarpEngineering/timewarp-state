#region Purpose
// A failed notification must leave the completed request intact.
#endregion

#region Design
// Fail only the nested publish so the original response can be checked by identity.
#endregion

namespace PostPipelineNotificationTests;

public class PostPipelineNotification_Should
{
  public async Task Return_The_Response_When_Publishing_Fails()
  {
    IPublisher<ClientPipeline> publisher = A.Fake<IPublisher<ClientPipeline>>();
    A.CallTo(() => publisher.Publish(A<PostPipelineNotification>._, A<CancellationToken>._)).Throws(new InvalidOperationException());
    PostPipelineNotificationRequestPostProcessor<object, object> postPipelineNotificationRequestPostProcessor = new
    (
      NullLogger<PostPipelineNotificationRequestPostProcessor<object, object>>.Instance, publisher
    );
    object response = new();
    object result = await postPipelineNotificationRequestPostProcessor.Handle
    (
      new object(), (_, _) => ValueTask.FromResult(response), CancellationToken.None
    );
    result.ShouldBeSameAs(response);
    A.CallTo(() => publisher.Publish(A<PostPipelineNotification>._, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
  }
}
