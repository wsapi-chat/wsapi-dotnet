using System.Text.Json;

namespace WSApi.Client.Models.Events;

/// <summary>
/// An event whose <c>eventType</c> is not known to this version of the SDK. The envelope is
/// complete and <see cref="BaseEvent.EventType"/> keeps the original value.
/// </summary>
public record UnknownEvent : BaseEvent
{
    /// <summary>The <c>eventData</c> value exactly as received, without interpretation.</summary>
    public JsonElement EventData { get; init; }
}
