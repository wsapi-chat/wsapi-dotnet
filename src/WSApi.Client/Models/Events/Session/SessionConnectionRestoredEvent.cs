using System;
using System.Text.Json.Serialization;

namespace WSApi.Client.Models.Events.Session;

/// <summary>
/// The connection to WhatsApp is back. Sent only after a <see cref="SessionConnectionLostEvent"/>; if the
/// instance is unpaired during the outage, a <see cref="SessionLoggedOutEvent"/> ends it instead.
/// </summary>
public record SessionConnectionRestoredEvent : BaseEvent
{
    [JsonPropertyName("disconnectedAt")] public DateTime DisconnectedAt { get; init; }
    [JsonPropertyName("connectedAt")] public DateTime ConnectedAt { get; init; }
}
