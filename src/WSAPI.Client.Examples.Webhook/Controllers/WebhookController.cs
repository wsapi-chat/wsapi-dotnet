using Microsoft.AspNetCore.Mvc;
using WSApi.Client;
using WSApi.Client.Models.Constants;
using WSApi.Client.Models.Events;
using WSApi.Client.Models.Events.Messages;
using WSApi.Client.Models.Events.Session;
using WSAPI.Client.Examples.Webhook.Authorization;

namespace WSAPI.Client.Examples.Webhook.Controllers;

[ApiController]
[Route("wsapi")]
public class WebhookController(ILogger<WebhookController> logger) : ControllerBase
{
    [WebhookAuthorization]
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(HttpContext.Request.Body);
        var json = await reader.ReadToEndAsync(cancellationToken);
        var evt = EventFactory.ParseEvent(json);
        
        switch (evt.EventType)
        {
            case EventTypes.Message:
                var messageEvent = (MessageEvent)evt;
                logger.LogInformation("Message received: {Text} From: {From} at {ReceivedAt}", messageEvent.Text, messageEvent.Sender.Id, messageEvent.ReceivedAt);
                break;

            case EventTypes.ConnectionLost:
                var lostEvent = (SessionConnectionLostEvent)evt;
                logger.LogWarning("Instance {InstanceId} disconnected since {DisconnectedAt}", lostEvent.InstanceId, lostEvent.DisconnectedAt);
                break;

            case EventTypes.ConnectionRestored:
                var restoredEvent = (SessionConnectionRestoredEvent)evt;
                logger.LogInformation("Instance {InstanceId} connected again at {ConnectedAt}", restoredEvent.InstanceId, restoredEvent.ConnectedAt);
                break;

            // Handle other event types as needed

            default:
                // Event types this SDK version does not know arrive as UnknownEvent
                if (evt is UnknownEvent unknownEvent)
                    logger.LogInformation("Unknown event type received: {EventType}", unknownEvent.EventType);
                break;
        }
        
        return Ok();
    }
}