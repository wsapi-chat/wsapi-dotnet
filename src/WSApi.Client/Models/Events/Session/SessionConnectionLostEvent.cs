using System;
using System.Text.Json.Serialization;

namespace WSApi.Client.Models.Events.Session;

/// <summary>
/// A paired instance has been disconnected from WhatsApp for 5 minutes in a row. Sent once per outage.
/// </summary>
public record SessionConnectionLostEvent : BaseEvent
{
    [JsonPropertyName("disconnectedAt")] public DateTime DisconnectedAt { get; init; }
}
