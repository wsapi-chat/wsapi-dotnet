using System.Net;
using System.Text;
using System.Text.Json;
using WSApi.Client.ApiClient;
using WSApi.Client.Models.Constants;
using WSApi.Client.Models.Events;
using WSApi.Client.Models.Events.Session;
using WSApi.Client.SSE;
using Xunit;

namespace WSApi.Client.Tests;

public class ConnectionEventTests
{
    private static readonly DateTime _disconnectedAt = new(2026, 12, 22, 16, 3, 0, DateTimeKind.Utc);

    private static string Envelope(string eventType, string eventData) =>
        $$"""{"eventId":"evt_1","instanceId":"ins_1","receivedAt":"2026-12-22T16:08:00Z","eventType":"{{eventType}}","eventData":{{eventData}}}""";

    private static void AssertEnvelope(BaseEvent evt, string eventType)
    {
        Assert.Equal("evt_1", evt.EventId);
        Assert.Equal("ins_1", evt.InstanceId);
        Assert.Equal(new DateTime(2026, 12, 22, 16, 8, 0, DateTimeKind.Utc), evt.ReceivedAt);
        Assert.Equal(eventType, evt.EventType);
    }

    private sealed class StubHandler(string body, string mediaType = "application/json") : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType)
            });
    }

    private static HttpClient Client(StubHandler handler) => new(handler) { BaseAddress = new Uri("https://contract.invalid") };

    [Fact]
    public void ConnectionLostIsTyped()
    {
        var evt = Assert.IsType<SessionConnectionLostEvent>(
            EventFactory.ParseEvent(Envelope("connection_lost", """{"disconnectedAt":"2026-12-22T16:03:00Z"}""")));
        AssertEnvelope(evt, EventTypes.ConnectionLost);
        Assert.Equal(_disconnectedAt, evt.DisconnectedAt);
        Assert.Equal(DateTimeKind.Utc, evt.DisconnectedAt.Kind);
    }

    [Fact]
    public void ConnectionRestoredIsTyped()
    {
        var evt = Assert.IsType<SessionConnectionRestoredEvent>(EventFactory.ParseEvent(Envelope("connection_restored",
            """{"disconnectedAt":"2026-12-22T16:03:00Z","connectedAt":"2026-12-22T16:20:00Z"}""")));
        AssertEnvelope(evt, EventTypes.ConnectionRestored);
        Assert.Equal(_disconnectedAt, evt.DisconnectedAt);
        Assert.Equal(_disconnectedAt.AddMinutes(17), evt.ConnectedAt);
    }

    [Theory]
    [InlineData("""{"nested":{"a":[1,2]},"eventId":"inner"}""")]
    [InlineData("""["a"]""")]
    [InlineData("null")]
    public void UnknownTypeKeepsEnvelopeAndRawData(string eventData)
    {
        var evt = Assert.IsType<UnknownEvent>(EventFactory.ParseEvent(Envelope("brand_new_event", eventData)));
        AssertEnvelope(evt, "brand_new_event");
        Assert.Equal(eventData, evt.EventData.GetRawText());
    }

    [Theory]
    [InlineData("eventId")]
    [InlineData("instanceId")]
    [InlineData("receivedAt")]
    [InlineData("eventType")]
    [InlineData("eventData")]
    public void IncompleteEnvelopeStillThrows(string missing)
    {
        foreach (var eventType in new[] { "brand_new_event", "connection_lost" })
        {
            var envelope = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Envelope(eventType, "{}"))!;
            envelope.Remove(missing);
            var ex = Assert.Throws<ArgumentException>(() => EventFactory.ParseEvent(JsonSerializer.Serialize(envelope)));
            Assert.Contains(missing, ex.Message);
        }
    }

    [Theory]
    [InlineData("connection_lost", """{"disconnectedAt":"not a date"}""")]
    [InlineData("connection_restored", """{"disconnectedAt":"2026-12-22T16:03:00Z","connectedAt":5}""")]
    [InlineData("connection_lost", "null")]
    [InlineData("message", "[]")]
    public void InvalidPayloadOfKnownTypeStillThrows(string eventType, string eventData) =>
        Assert.Throws<ArgumentException>(() => EventFactory.ParseEvent(Envelope(eventType, eventData)));

    [Fact]
    public void InvalidJsonStillThrows() =>
        Assert.Throws<ArgumentException>(() => EventFactory.ParseEvent("{"));

    [Theory]
    [InlineData("\"evt_1\"", "5", typeof(InvalidOperationException))]
    [InlineData("\"evt_1\"", "null", typeof(ArgumentException))]
    [InlineData("\"2026-12-22T16:08:00Z\"", "\"not a date\"", typeof(FormatException))]
    [InlineData("\"2026-12-22T16:08:00Z\"", "5", typeof(InvalidOperationException))]
    public void InvalidEnvelopeValuesKeepTheirExceptions(string value, string replacement, Type expected) =>
        Assert.Throws(expected, () => EventFactory.ParseEvent(Envelope("brand_new_event", "{}").Replace(value, replacement)));

    [Fact]
    public void NonObjectRootKeepsItsException() =>
        Assert.Throws<InvalidOperationException>(() => EventFactory.ParseEvent("[]"));

    [Fact]
    public async Task SseDeliversConnectionAndUnknownEvents()
    {
        var body = "data: " + Envelope("connection_lost", """{"disconnectedAt":"2026-12-22T16:03:00Z"}""") + "\n\n"
            + "data: " + Envelope("brand_new_event", "{}") + "\n\n";
        using var handler = new StubHandler(body, "text/event-stream");
        using var http = Client(handler);
        using var sse = new SSEClient(http);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var events = new List<BaseEvent>();
        sse.RawEventReceived += (_, args) =>
        {
            events.Add(EventFactory.ParseEvent(args.RawJson));
            if (events.Count == 2)
                cts.Cancel();
        };

        await sse.StartAsync(cts.Token);
        await sse.StopAsync();

        Assert.Collection(events,
            e => Assert.IsType<SessionConnectionLostEvent>(e),
            e => Assert.IsType<UnknownEvent>(e));
    }

    [Theory]
    [InlineData("""{"connectionStatus":"disconnected","connectionStatusSince":"2026-12-22T16:03:00Z"}""", "disconnected", true)]
    [InlineData("""{"connectionStatus":"some_future_value","connectionStatusSince":"2026-12-22T16:03:00Z"}""", "some_future_value", true)]
    [InlineData("""{"connectionStatus":null,"connectionStatusSince":null}""", null, false)]
    [InlineData("{}", null, false)]
    public async Task AccountInstancesExposeOptionalConnectionStatus(string instance, string? status, bool hasSince)
    {
        DateTime? since = hasSince ? _disconnectedAt : null;

        using var detailHandler = new StubHandler(instance);
        using var detailHttp = Client(detailHandler);
        var detail = await new AccountClient(detailHttp).GetInstance("ins_1");
        Assert.Equal(status, detail.ConnectionStatus);
        Assert.Equal(since, detail.ConnectionStatusSince);

        using var listHandler = new StubHandler("""{"items":[""" + instance + "]}");
        using var listHttp = Client(listHandler);
        var item = Assert.Single((await new AccountClient(listHttp).ListInstances()).Items);
        Assert.Equal(status, item.ConnectionStatus);
        Assert.Equal(since, item.ConnectionStatusSince);
    }
}
