using FDJWageringFeed.Domain;
using FDJWageringFeed.Infrastructure.Repositories;
using FDJWageringFeed.Infrastructure.WebSockets;
using FDJWageringFeed.Options;
using Microsoft.Extensions.Options;
using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace FDJWageringFeed.Feed;

public class WageringFeedConsumer : BackgroundService
{
    //private readonly IWebSocketClient _ws;
    private readonly IWebSocketClientFactory _wsFactory;
    private readonly IBetRepository _repo;
    private readonly WageringFeedOptions _options;
    private readonly ILogger<WageringFeedConsumer> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public WageringFeedConsumer(IWebSocketClientFactory wsFactory,
                                //IWebSocketClient ws,
                                IBetRepository repo,
                                IOptions<WageringFeedOptions> options,
                                ILogger<WageringFeedConsumer> logger)
    {
        //_ws = ws;
        _wsFactory = wsFactory;
        _repo = repo;
        _options = options.Value;
        _logger = logger;
    }


    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        _logger.LogInformation("Wagering feed consumer starting");

        var feedUri = new Uri($"{_options.WebSocketUrl}?candidateId={_options.CandidateId}");

        int retry = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var ws = _wsFactory.Create();

                await ws.ConnectAsync(feedUri, stoppingToken);

                _logger.LogInformation("Connected to wagering feed at {FeedUrl}", feedUri);

                retry = 0;

                await ConsumeFeed(ws, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Feed consumer shutting down");

                break;
            }
            catch (Exception ex)
            {
                retry++;

                var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, retry)));

                _logger.LogWarning(ex, "Feed connection failed. Reconnecting in {Delay} seconds", delay.TotalSeconds);

                await Task.Delay(delay, stoppingToken);
            }
        }
    }


    internal async Task ConsumeFeed(IWebSocketClient ws, CancellationToken stoppingToken)
    {
        var pool = ArrayPool<byte>.Shared;

        byte[] receiveBuffer = pool.Rent(4096);
        byte[] messageBuffer = pool.Rent(8192);

        var maxMessageSize = _options.MaxMessageSize;

        try
        {
            while (!stoppingToken.IsCancellationRequested && ws.State == WebSocketState.Open)
            {
                int offset = 0;
                WebSocketReceiveResult result;

                do
                {
                    result = await ws.ReceiveAsync(receiveBuffer, stoppingToken);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _logger.LogInformation("WebSocket close frame received");
                        await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", stoppingToken);
                        return;
                    }

                    if (offset + result.Count > maxMessageSize)
                    {
                        throw new InvalidOperationException($"WebSocket message exceeded maximum size ({maxMessageSize} bytes)");
                    }

                    if (offset + result.Count > messageBuffer.Length)
                    {
                        var newBuffer = pool.Rent(messageBuffer.Length * 2);

                        Buffer.BlockCopy(messageBuffer, 0, newBuffer, 0, offset);

                        pool.Return(messageBuffer);
                        messageBuffer = newBuffer;
                    }

                    Buffer.BlockCopy(receiveBuffer, 0, messageBuffer, offset, result.Count);

                    offset += result.Count;

                } while (!result.EndOfMessage);

                var reader = new Utf8JsonReader(messageBuffer.AsSpan(0, offset));

                BaseMessage? message;

                try
                {
                    message = JsonSerializer.Deserialize<BaseMessage>(ref reader, JsonOptions);
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to deserialize feed message");
                    continue;
                }

                if (message == null)
                {
                    _logger.LogWarning("Received null message from wagering feed");
                    continue;
                }

                _logger.LogDebug("Received message type {MessageType}", message.Type);

                switch (message.Type)
                {
                    case MessageType.BetPlaced:
                        {
                            Bet? bet;

                            try
                            {
                                bet = message.Payload.Deserialize<Bet>(JsonOptions);
                            }
                            catch (JsonException ex)
                            {
                                _logger.LogWarning(ex, "Failed to deserialize Bet payload at {Timestamp}", message.Timestamp);
                                break;
                            }

                            if (bet == null)
                            {
                                _logger.LogWarning("Bet payload was null at {Timestamp}", message.Timestamp);
                                break;
                            }

                            await _repo.AddBetAsync(bet);
                            break;
                        }

                    case MessageType.EndOfFeed:
                        _logger.LogInformation("EndOfFeed message received. Closing WebSocket connection.");
                        return;
                }
            }
        }
        finally
        {
            pool.Return(receiveBuffer);
            pool.Return(messageBuffer);
        }
    }




}