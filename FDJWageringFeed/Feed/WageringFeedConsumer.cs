using FDJWageringFeed.Domain;
using FDJWageringFeed.Infrastructure.Repositories;
using FDJWageringFeed.Options;
using Microsoft.Extensions.Options;
using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace FDJWageringFeed.Feed;

public class WageringFeedConsumer : BackgroundService
{
    private readonly IBetRepository _repo;
    private readonly WageringFeedOptions _options;
    private readonly ILogger<WageringFeedConsumer> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public WageringFeedConsumer(IBetRepository repo,
                                IOptions<WageringFeedOptions> options,
                                ILogger<WageringFeedConsumer> logger)
    {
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
                using var ws = new ClientWebSocket();

                await ws.ConnectAsync(feedUri, stoppingToken);

                _logger.LogInformation("Connected to wagering feed at {FeedUrl}", feedUri);

                retry = 0;

                await ConsumeFeed(ws, stoppingToken);
            }
            catch (OperationCanceledException)
            {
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


    private async Task ConsumeFeed(ClientWebSocket ws, CancellationToken stoppingToken)
    {
        var pool = ArrayPool<byte>.Shared;

        byte[] receiveBuffer = pool.Rent(4097);
        byte[] messageBuffer = pool.Rent(8192);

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
                        await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", stoppingToken);

                        return;
                    }

                    // Resize if messageBuffer is too small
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
                var message = JsonSerializer.Deserialize<BaseMessage>(ref reader, JsonOptions);

                if (message == null)
                {
                    _logger.LogWarning("Received null message from wagering feed");
                    continue;
                }

                _logger.LogDebug("Received message type {MessageType}", message.Type);

                if (message.Type == MessageType.BetPlaced)
                {
                    var bet = message.Payload.Deserialize<Bet>();

                    if (bet == null)
                    {
                        _logger.LogWarning("Failed to deserialize Bet payload at {Timestamp}", message.Timestamp);
                    }
                    else
                    {
                        _repo.AddBet(bet);
                        //_logger.LogDebug("Bet ingested for customer {CustomerId}", bet.CustomerId);
                    }
                }

                if (message.Type == MessageType.EndOfFeed)
                {
                    _logger.LogInformation("EndOfFeed message received. Closing WebSocket connection.");
                    break;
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