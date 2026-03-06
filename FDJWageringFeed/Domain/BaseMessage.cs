using System.Text.Json;
using System.Text.Json.Serialization;

namespace FDJWageringFeed.Domain;

public class BaseMessage
{
    public MessageType Type { get; set; }

    public JsonElement Payload { get; set; }

    public DateTime Timestamp { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MessageType
{
    Fixture,
    BetPlaced,
    EndOfFeed
}