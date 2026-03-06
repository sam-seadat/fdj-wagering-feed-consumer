using System.Net.WebSockets;

namespace FDJWageringFeed.Infrastructure.WebSockets
{
    public interface IWebSocketClient
    {
        Task ConnectAsync(Uri uri, CancellationToken token);

        Task<WebSocketReceiveResult> ReceiveAsync(
            ArraySegment<byte> buffer,
            CancellationToken token);

        Task CloseAsync(
            WebSocketCloseStatus status,
            string description,
            CancellationToken token);

        WebSocketState State { get; }
    }
}
