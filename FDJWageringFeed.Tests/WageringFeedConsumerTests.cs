using FDJWageringFeed.Domain;
using FDJWageringFeed.Feed;
using FDJWageringFeed.Infrastructure.Repositories;
using FDJWageringFeed.Infrastructure.WebSockets;
using FDJWageringFeed.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MSOptions = Microsoft.Extensions.Options.Options;

namespace FDJWageringFeed.Tests;

public class WageringFeedConsumerTests
{
    private readonly Mock<IWebSocketClient> _ws = new();
    private readonly Mock<IWebSocketClientFactory> _wsFactory = new();
    private readonly Mock<IBetRepository> _repo = new();
    private readonly Mock<ILogger<WageringFeedConsumer>> _logger = new();

    private WageringFeedConsumer CreateConsumer()
    {
        var options = MSOptions.Create(new WageringFeedOptions
        {
            WebSocketUrl = "ws://localhost",
            CandidateId = "test",
            MaxMessageSize = 65536
        });

        _wsFactory.Setup(f => f.Create()).Returns(_ws.Object);

        return new WageringFeedConsumer(
            _wsFactory.Object,
            _repo.Object,
            options,
            _logger.Object);
    }

    private void SetupWebSocketMessage(string json)
    {
        var data = Encoding.UTF8.GetBytes(json);

        _ws.SetupSequence(x => x.State)
           .Returns(WebSocketState.Open)
           .Returns(WebSocketState.Closed);

        _ws.Setup(x => x.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
           .ReturnsAsync((ArraySegment<byte> buffer, CancellationToken _) =>
           {
               Array.Copy(data, buffer.Array!, data.Length);

               return new WebSocketReceiveResult(
                   data.Length,
                   WebSocketMessageType.Text,
                   true);
           });
    }

    [Fact]
    public async Task ConsumeFeed_ShouldAddBet_WhenBetPlacedMessageReceived()
    {
        var consumer = CreateConsumer();

        var bet = new Bet
        {
            FixtureId = 1001,
            OutcomeKey = "TEAM_A_WIN",
            CustomerId = 42,
            Odds = 2.5m,
            Stake = 10m
        };

        var message = new BaseMessage
        {
            Type = MessageType.BetPlaced,
            Timestamp = DateTime.UtcNow,
            Payload = JsonSerializer.SerializeToElement(bet)
        };

        var json = JsonSerializer.Serialize(message);

        SetupWebSocketMessage(json);

        await consumer.ConsumeFeed(_ws.Object, CancellationToken.None);

        _repo.Verify(r => r.AddBetAsync(It.IsAny<Bet>()), Times.Once);
    }

    [Fact]
    public async Task ConsumeFeed_ShouldIgnoreInvalidJson()
    {
        var consumer = CreateConsumer();

        SetupWebSocketMessage("invalid-json");

        await consumer.ConsumeFeed(_ws.Object, CancellationToken.None);

        _repo.Verify(r => r.AddBetAsync(It.IsAny<Bet>()), Times.Never);
    }

    [Fact]
    public async Task ConsumeFeed_ShouldStop_WhenEndOfFeedReceived()
    {
        var consumer = CreateConsumer();

        var message = new BaseMessage
        {
            Type = MessageType.EndOfFeed,
            Timestamp = DateTime.UtcNow,
            Payload = JsonDocument.Parse("{}").RootElement
        };

        var json = JsonSerializer.Serialize(message);

        SetupWebSocketMessage(json);

        await consumer.ConsumeFeed(_ws.Object, CancellationToken.None);

        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ConsumeFeed_ShouldIgnoreInvalidBetPayload()
    {
        var consumer = CreateConsumer();

        var message = """
        {
            "type":"BetPlaced",
            "timestamp":"2024-01-01T00:00:00Z",
            "payload":"invalid"
        }
        """;

        SetupWebSocketMessage(message);

        await consumer.ConsumeFeed(_ws.Object, CancellationToken.None);

        _repo.Verify(r => r.AddBetAsync(It.IsAny<Bet>()), Times.Never);
    }
}