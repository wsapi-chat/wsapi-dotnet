using System;
using System.Collections.Generic;
using System.Text.Json;
using WSApi.Client.Models.Constants;
using WSApi.Client.Models.Events;
using WSApi.Client.Models.Events.Calls;
using WSApi.Client.Models.Events.Chats;
using WSApi.Client.Models.Events.Contacts;
using WSApi.Client.Models.Events.Groups;
using WSApi.Client.Models.Events.Messages;
using WSApi.Client.Models.Events.Newsletters;
using WSApi.Client.Models.Events.Session;
using WSApi.Client.Models.Events.Users;

namespace WSApi.Client
{
    public static class EventFactory
    {
        private static readonly Dictionary<string, Type> _eventTypes = new()
        {
            [EventTypes.LoggedIn] = typeof(SessionLoggedInEvent),
            [EventTypes.LoggedOut] = typeof(SessionLoggedOutEvent),
            [EventTypes.LoginError] = typeof(SessionLoginErrorEvent),
            [EventTypes.InitialSyncFinished] = typeof(SessionInitialSyncFinished),
            [EventTypes.ConnectionLost] = typeof(SessionConnectionLostEvent),
            [EventTypes.ConnectionRestored] = typeof(SessionConnectionRestoredEvent),
            [EventTypes.ChatPresence] = typeof(ChatPresenceEvent),
            [EventTypes.ChatSetting] = typeof(ChatSettingEvent),
            [EventTypes.ChatPushName] = typeof(ChatPushNameEvent),
            [EventTypes.ChatPicture] = typeof(ChatPictureEvent),
            [EventTypes.ChatStatus] = typeof(ChatStatusEvent),
            [EventTypes.Message] = typeof(MessageEvent),
            [EventTypes.MessageDelete] = typeof(MessageDeleteEvent),
            [EventTypes.MessageHistorySync] = typeof(MessageHistorySyncEvent),
            [EventTypes.MessageRead] = typeof(MessageReadEvent),
            [EventTypes.MessageStar] = typeof(MessageStarEvent),
            [EventTypes.Contact] = typeof(ContactEvent),
            [EventTypes.Group] = typeof(GroupEvent),
            [EventTypes.UserPresence] = typeof(UserPresenceEvent),
            [EventTypes.CallOffer] = typeof(CallOfferEvent),
            [EventTypes.CallAccept] = typeof(CallAcceptEvent),
            [EventTypes.CallTerminate] = typeof(CallTerminateEvent),
            [EventTypes.Newsletter] = typeof(NewsletterEvent),
        };

        /// <summary>
        /// Parses a webhook or SSE payload into its typed event. An <c>eventType</c> this version does not
        /// know returns an <see cref="UnknownEvent"/> with the raw <c>eventData</c>.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// The JSON is empty or malformed, an envelope property is missing or a null string, or the payload of
        /// a known event type is invalid.
        /// </exception>
        /// <exception cref="FormatException"><c>receivedAt</c> is a string but not a valid date.</exception>
        /// <exception cref="InvalidOperationException">
        /// The JSON root is not an object, or an envelope property has an unexpected JSON type.
        /// </exception>
        public static BaseEvent ParseEvent(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new ArgumentException("JSON cannot be null or empty", nameof(json));

            try
            {
                using var document = JsonDocument.Parse(json);
                var rootElement = document.RootElement;

                if (!rootElement.TryGetProperty("eventId", out var jsonEventId))
                    throw new ArgumentException("Missing required property: eventId");

                if (!rootElement.TryGetProperty("receivedAt", out var jsonReceivedAtProp))
                    throw new ArgumentException("Missing required property: receivedAt");
        
                if (!rootElement.TryGetProperty("instanceId", out var jsonInstanceId))
                    throw new ArgumentException("Missing required property: instanceId");
        
                if (!rootElement.TryGetProperty("eventType", out var jsonEventType))
                    throw new ArgumentException("Missing required property: eventType");
        
                if (!rootElement.TryGetProperty("eventData", out var jsonEventData))
                    throw new ArgumentException("Missing required property: eventData");

                var eventId = jsonEventId.GetString() ?? throw new ArgumentException("EventId property is null or empty");
                var receivedAt = jsonReceivedAtProp.GetDateTime();
                var instanceId = jsonInstanceId.GetString() ?? throw new ArgumentException("InstanceId property is null or empty");
                var eventType = jsonEventType.GetString() ?? throw new ArgumentException("EventType property is null or empty");

                if (!_eventTypes.TryGetValue(eventType, out var targetType))
                {
                    return new UnknownEvent
                    {
                        EventId = eventId,
                        InstanceId = instanceId,
                        ReceivedAt = receivedAt,
                        EventType = eventType,
                        // Clone: the element must outlive the JsonDocument disposed on return.
                        EventData = jsonEventData.Clone()
                    };
                }

                var evt = jsonEventData.Deserialize(targetType) ?? throw new JsonException($"Failed to deserialize {eventType}");
                var baseEvent = (BaseEvent) evt;
                baseEvent.EventId = eventId;
                baseEvent.InstanceId = instanceId!;
                baseEvent.ReceivedAt = receivedAt;
                baseEvent.EventType = eventType;

                return baseEvent;
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("Invalid JSON format", nameof(json), ex);
            }
        }
    }
}