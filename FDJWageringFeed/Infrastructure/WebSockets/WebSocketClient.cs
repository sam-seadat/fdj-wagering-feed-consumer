using System.Net.WebSockets;

namespace FDJWageringFeed.Infrastructure.WebSockets
{
    public class WebSocketClient : IWebSocketClient
    {
        private readonly ClientWebSocket _ws = new();

        public WebSocketState State => _ws.State;

        public Task ConnectAsync(Uri uri, CancellationToken token)
            => _ws.ConnectAsync(uri, token);

        public Task<WebSocketReceiveResult> ReceiveAsync(
            ArraySegment<byte> buffer,
            CancellationToken token)
            => _ws.ReceiveAsync(buffer, token);

        public Task CloseAsync(
            WebSocketCloseStatus status,
            string description,
            CancellationToken token)
            => _ws.CloseAsync(status, description, token);
    }
}
