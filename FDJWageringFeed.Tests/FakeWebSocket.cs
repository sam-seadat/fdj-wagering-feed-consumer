using System.Net.WebSockets;
using System.Text;

public class FakeWebSocket : WebSocket
{
    private readonly byte[] _data;
    private bool _sent;
    private WebSocketState _state = WebSocketState.Open;

    public FakeWebSocket(string message)
    {
        _data = Encoding.UTF8.GetBytes(message);
    }

    public override WebSocketState State => _state;

    public override WebSocketCloseStatus? CloseStatus => null;

    public override string? CloseStatusDescription => null;

    public override string? SubProtocol => null;

    public override void Abort() { }

    public override Task CloseAsync(WebSocketCloseStatus closeStatus,
        string? statusDescription,
        CancellationToken cancellationToken)
    {
        _state = WebSocketState.Closed;
        return Task.CompletedTask;
    }

    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus,
        string? statusDescription,
        CancellationToken cancellationToken)
    {
        _state = WebSocketState.CloseSent;
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _state = WebSocketState.Closed;
    }

    public override Task<WebSocketReceiveResult> ReceiveAsync(
        ArraySegment<byte> buffer,
        CancellationToken cancellationToken)
    {
        if (_sent)
        {
            _state = WebSocketState.Closed;

            return Task.FromResult(
                new WebSocketReceiveResult(
                    0,
                    WebSocketMessageType.Close,
                    true));
        }

        Array.Copy(_data, buffer.Array!, _data.Length);

        _sent = true;

        return Task.FromResult(
            new WebSocketReceiveResult(
                _data.Length,
                WebSocketMessageType.Text,
                true));
    }

    public override Task SendAsync(ArraySegment<byte> buffer,
        WebSocketMessageType messageType,
        bool endOfMessage,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}