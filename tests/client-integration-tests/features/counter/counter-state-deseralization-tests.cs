#region Purpose
// Checks that CounterState serializes and deserializes with System.Text.Json, including its Guid.
#endregion

#region Design
// Uses default JsonSerializerOptions so the [JsonConstructor] (guid, count) is exercised; mirrors the BlueState tests.

// Arrange
// Act
// Assert
#endregion

namespace CounterState_;

public class JsonSerializer_Should : BaseTest
{
  private CounterState CounterState { get; }
  private JsonSerializerOptions JsonSerializerOptions { get; }
  
  public JsonSerializer_Should(ClientHost clientHost) : base(clientHost)
  {
    CounterState = Store.GetState<CounterState>();
    JsonSerializerOptions = new JsonSerializerOptions();
  }

  public void Deserialize_Given_String()
  {
    const string serializedData = """
      {"Count":8,"Guid":"e83494e8-d177-42c2-ac6f-22b8ba878935"}
      """;

    var counterState = (CounterState?)JsonSerializer.Deserialize(serializedData, typeof(CounterState), JsonSerializerOptions);
    
    counterState.ShouldNotBeNull();
    counterState!.Count.ShouldBe(8);
    counterState.Guid.ToString().ShouldBe("e83494e8-d177-42c2-ac6f-22b8ba878935");
  }
  
  public void Serialize_And_Deserialize()
  {
    CounterState.Initialize(count: 8);

    string data = JsonSerializer.Serialize(CounterState, JsonSerializerOptions);
    CounterState? deserializedCounterState = JsonSerializer.Deserialize<CounterState>(data);

    deserializedCounterState.ShouldNotBeNull();
    deserializedCounterState!.Count.ShouldBe(8);
  }
}
