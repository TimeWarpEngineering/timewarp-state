#region Purpose
// Pack complete spans into bounded UTF-8 request bodies for both exporters.
#endregion

#region Design
// Count the actual encoded item, optional comma and closing ]}. A null entry marks
// an indivisible oversized span so the sender can report it and keep its neighbors.
#endregion

namespace TimeWarp.State.DevTools.Export;

internal static class SpanBatches
{
  public static IEnumerable<byte[]?> Encode(IEnumerable<SpanIngestItem> spans)
  {
    using MemoryStream memoryStream = new();
    using Utf8JsonWriter utf8JsonWriter = new(memoryStream);
    StartDocument();
    long headerBytes = memoryStream.Length;
    foreach (SpanIngestItem spanIngestItem in spans)
    {
      byte[] item = JsonSerializer.SerializeToUtf8Bytes(spanIngestItem, SpanIngestJsonContext.Default.SpanIngestItem);
      if (memoryStream.Length > headerBytes && memoryStream.Length + 1 + item.Length + 2 > IngestSchema.MaxBodyBytes)
      {
        yield return FinishDocument();
        memoryStream.SetLength(0);
        utf8JsonWriter.Reset(memoryStream);
        StartDocument();
      }

      if (headerBytes + item.Length + 2 > IngestSchema.MaxBodyBytes)
      {
        yield return null;
        continue;
      }

      utf8JsonWriter.WriteRawValue(item, skipInputValidation: true);
      utf8JsonWriter.Flush();
    }

    if (memoryStream.Length > headerBytes)
    {
      yield return FinishDocument();
    }

    void StartDocument()
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteNumber(nameof(SpanIngestDocument.SchemaVersion), IngestSchema.CurrentVersion);
      utf8JsonWriter.WriteStartArray(nameof(SpanIngestDocument.Spans));
      utf8JsonWriter.Flush();
    }

    byte[] FinishDocument()
    {
      utf8JsonWriter.WriteEndArray();
      utf8JsonWriter.WriteEndObject();
      utf8JsonWriter.Flush();
      return memoryStream.ToArray();
    }
  }
}
