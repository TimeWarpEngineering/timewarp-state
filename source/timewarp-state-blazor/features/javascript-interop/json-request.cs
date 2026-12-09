#region Purpose
// Template request types (BaseJsonRequest, JsonRequest<TPayload>) showing consumers how to shape JSON requests sent to
// JavaScript.
#endregion

#region Design
// Not used by the library itself. Every request carries a RequestType string so JavaScript can tell requests apart.

// Represents a base class for JSON requests sent to JavaScript functions.
// This class ensures that every request includes a request type, which can be used
// to differentiate between various types of requests in JavaScript.
// Although this class is not used directly within this library, it serves as a template
// for consumers of the library to understand how to structure their JSON requests.
// This helps maintain consistency and clarity when performing JavaScript interop operations.
// Represents a JSON request with a payload sent to JavaScript functions.
// This class extends BaseJsonRequest by adding a payload, allowing for
// flexible and type-safe data to be included in the request.
// The type of the payload included in the request.
// for consumers of the library to understand how to structure their JSON requests with payloads.
#endregion

namespace TimeWarp.Features.JavaScriptInterop;

public class BaseJsonRequest
{
  public string RequestType { get; set; }

  public BaseJsonRequest(string requestType) 
  {
    RequestType = requestType;
  }
}

public class JsonRequest<TPayload> : BaseJsonRequest
{
  public TPayload Payload { get; set; }

  public JsonRequest(TPayload payload, string requestType)
      : base(requestType)
  {
    Payload = payload;
  }
}
