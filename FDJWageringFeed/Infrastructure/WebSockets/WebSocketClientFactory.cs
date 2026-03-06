namespace FDJWageringFeed.Infrastructure.WebSockets
{
    public class WebSocketClientFactory : IWebSocketClientFactory
    {
        public IWebSocketClient Create()
        {
            return new WebSocketClient();
        }
    }
}
