namespace FDJWageringFeed.Infrastructure.WebSockets
{
    public interface IWebSocketClientFactory
    {
        IWebSocketClient Create();
    }
}
