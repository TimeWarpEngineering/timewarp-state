#region Purpose
// Copies one TimeWarp.State activity into the DevTools ingest document.
#endregion

#region Design
// Shared by the server exporter and the WASM exporter (the WASM project compiles this file).
// The copy is complete before the method returns, because ActivityStopped may dispose the activity
// as soon as the callback returns. No HTTP and no runtime stamp live here: each exporter stamps
// timewarp.state.runtime for the process it runs in.

// Builds an ingest item, or null when activity is not a captured TimeWarp.State span.
#endregion

namespace TimeWarp.State.DevTools.Export;

internal static class SpanIngestMapping
{
  internal static SpanIngestItem? FromActivity(Activity activity)
  {
    ArgumentNullException.ThrowIfNull(activity);
    if (!string.Equals(activity.Source.Name, InspectorCapture.ActivitySourceName, StringComparison.Ordinal))
    {
      return null;
    }

    string? stateTypeName = Tag(activity, InspectorCapture.StateTypeTagName);
    string? inspectorTag = Tag(activity, InspectorCapture.InspectorTagName);
    if (!InspectorCapture.ShouldCapture(stateTypeName, inspectorTag))
    {
      return null;
    }

    SpanIngestItem spanIngestItem = new()
    {
      Name = activity.DisplayName ?? activity.OperationName,
      TraceId = activity.TraceId.ToString(),
      SpanId = activity.SpanId.ToString(),
      Status = activity.Status.ToString(),
      StartTimeUnixMilliseconds = new DateTimeOffset(activity.StartTimeUtc).ToUnixTimeMilliseconds(),
      DurationMilliseconds = activity.Duration.TotalMilliseconds,
      Attributes = StringTags(activity.TagObjects)
    };

    foreach (ActivityEvent activityEvent in activity.Events)
    {
      spanIngestItem.Events.Add
      (
        new SpanIngestEvent
        {
          Name = activityEvent.Name,
          Attributes = StringTags(activityEvent.Tags)
        }
      );
    }

    return spanIngestItem;
  }

  private static string? Tag(Activity activity, string name)
  {
    object? value = activity.GetTagItem(name);
    return value as string ?? value?.ToString();
  }

  private static Dictionary<string, string> StringTags(IEnumerable<KeyValuePair<string, object?>> tags)
  {
    Dictionary<string, string> attributes = [];
    foreach (KeyValuePair<string, object?> keyValuePair in tags)
    {
      if (keyValuePair.Value is null)
      {
        continue;
      }

      attributes[keyValuePair.Key] = keyValuePair.Value as string ?? keyValuePair.Value.ToString() ?? "";
    }

    return attributes;
  }
}
