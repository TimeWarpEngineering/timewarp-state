#region Purpose
// Checks that BlueState serializes and deserializes with System.Text.Json, including its Guid.
#endregion

#region Design
// Uses default JsonSerializerOptions (PascalCase) so the [JsonConstructor] (guid, count) is exercised; the round trip
// test relies on Initialize setting Count to 2.

// Arrange
// Act
// Assert
#endregion

namespace BlueState_;

public class JsonSerializer_Should : BaseTest
{
  private BlueState BlueState { get; }
  private JsonSerializerOptions JsonSerializerOptions { get; }
  
  public JsonSerializer_Should(ClientHost clientHost) : base(clientHost)
  {
    BlueState = Store.GetState<BlueState>();
    JsonSerializerOptions = new JsonSerializerOptions();
  }

  public void Deserialize_Given_String()
  {
    const string serializedData = """
      {"Count":8,"Guid":"e83494e8-d177-42c2-ac6f-22b8ba878935"}
      """;

    var blueState = (BlueState?)JsonSerializer.Deserialize(serializedData, typeof(BlueState), JsonSerializerOptions);
    
    blueState.ShouldNotBeNull();
    blueState!.Count.ShouldBe(8);
    blueState.Guid.ToString().ShouldBe("e83494e8-d177-42c2-ac6f-22b8ba878935");
  }
  
  public void Serialize_And_Deserialize()
  {
    BlueState.Initialize();

    string data = JsonSerializer.Serialize(BlueState, JsonSerializerOptions);
    BlueState? deserializedBlueState = JsonSerializer.Deserialize<BlueState>(data);

    deserializedBlueState.ShouldNotBeNull();
    deserializedBlueState!.Count.ShouldBe(2);
  }
}
