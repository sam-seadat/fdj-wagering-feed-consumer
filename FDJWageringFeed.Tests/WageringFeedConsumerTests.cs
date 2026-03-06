using FDJWageringFeed.Domain;
using FDJWageringFeed.Feed;
using FDJWageringFeed.Infrastructure.Repositories;
using FDJWageringFeed.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Text.Json;
using MSOptions = Microsoft.Extensions.Options.Options;

namespace FDJWageringFeed.Tests;



public class WageringFeedConsumerTests
{
    private readonly Mock<IBetRepository> _repo = new();
    private readonly Mock<ILogger<WageringFeedConsumer>> _logger = new();

    private WageringFeedConsumer CreateConsumer()
    {
        var options = MSOptions.Create(new WageringFeedOptions
        {
            WebSocketUrl = "ws://localhost",
            CandidateId = "test"
        });

        return new WageringFeedConsumer(_repo.Object, options, _logger.Object);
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

        var ws = new FakeWebSocket(json);

        await consumer.ConsumeFeed(ws, CancellationToken.None);

        _repo.Verify(r => r.AddBet(It.IsAny<Bet>()), Times.Once);
    }


    [Fact]
    public async Task ConsumeFeed_ShouldIgnoreInvalidJson()
    {
        var consumer = CreateConsumer();

        var ws = new FakeWebSocket("invalid-json");

        await consumer.ConsumeFeed(ws, CancellationToken.None);

        _repo.Verify(r => r.AddBet(It.IsAny<Bet>()), Times.Never);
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

        var ws = new FakeWebSocket(json);

        await consumer.ConsumeFeed(ws, CancellationToken.None);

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

        var ws = new FakeWebSocket(message);

        await consumer.ConsumeFeed(ws, CancellationToken.None);

        _repo.Verify(r => r.AddBet(It.IsAny<Bet>()), Times.Never);
    }
}