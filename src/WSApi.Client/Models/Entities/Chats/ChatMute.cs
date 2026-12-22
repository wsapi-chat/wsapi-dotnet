using System;
using System.Text.Json.Serialization;

namespace WSApi.Client.Models.Entities.Chats;

public record ChatMute
{
    [JsonPropertyName("isMuted")] public bool IsMuted { get; init; }
    [JsonPropertyName("muteEndTime")] public DateTime? MutedEndTime { get; init; }
}