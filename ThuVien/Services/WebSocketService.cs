using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace ThuVien.Services
{
    public class WebSocketService : IWebSocketService
    {
        private static readonly ConcurrentDictionary<string, WebSocketConnection> _connections = new();

        public async Task HandleWebSocketAsync(HttpContext context)
        {
            var webSocket = await context.WebSockets.AcceptWebSocketAsync();
            var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if (string.IsNullOrEmpty(userId))
            {
                await webSocket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Authentication required", CancellationToken.None);
                return;
            }

            var connectionId = Guid.NewGuid().ToString();
            var connection = new WebSocketConnection(connectionId, userId, webSocket);
            
            _connections.TryAdd(connectionId, connection);

            try
            {
                await HandleConnectionAsync(connection);
            }
            finally
            {
                _connections.TryRemove(connectionId, out _);
                if (webSocket.State == WebSocketState.Open)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Connection closed", CancellationToken.None);
                }
            }
        }

        private async Task HandleConnectionAsync(WebSocketConnection connection)
        {
            var buffer = new byte[1024 * 4];
            
            while (connection.WebSocket.State == WebSocketState.Open)
            {
                try
                {
                    var result = await connection.WebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        await HandleMessageAsync(connection, message);
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }
                }
                catch (WebSocketException)
                {
                    break;
                }
            }
        }

        private async Task HandleMessageAsync(WebSocketConnection connection, string message)
        {
            try
            {
                var messageObj = JsonSerializer.Deserialize<WebSocketMessage>(message);
                
                switch (messageObj?.Type?.ToLower())
                {
                    case "ping":
                        await SendToConnectionAsync(connection, new { type = "pong", timestamp = DateTime.Now });
                        break;
                    case "subscribe":
                        // Handle subscription to specific channels
                        connection.Channels.Add(messageObj.Channel ?? "general");
                        await SendToConnectionAsync(connection, new { type = "subscribed", channel = messageObj.Channel });
                        break;
                    case "unsubscribe":
                        // Handle unsubscription
                        connection.Channels.Remove(messageObj.Channel ?? "general");
                        await SendToConnectionAsync(connection, new { type = "unsubscribed", channel = messageObj.Channel });
                        break;
                }
            }
            catch (JsonException)
            {
                // Invalid JSON, ignore
            }
        }

        public async Task SendMessageToUserAsync(string userId, string message)
        {
            var userConnections = _connections.Values.Where(c => c.UserId == userId);
            
            foreach (var connection in userConnections)
            {
                try
                {
                    await SendToConnectionAsync(connection, new { type = "message", content = message, timestamp = DateTime.Now });
                }
                catch
                {
                    // Connection may be closed, will be cleaned up
                }
            }
        }

        public async Task SendMessageToAllAsync(string message)
        {
            var tasks = _connections.Values.Select(connection => 
                SendToConnectionAsync(connection, new { type = "broadcast", content = message, timestamp = DateTime.Now }));
            
            await Task.WhenAll(tasks);
        }

        public async Task SendNotificationAsync(string userId, object notification)
        {
            var userConnections = _connections.Values.Where(c => c.UserId == userId);
            
            foreach (var connection in userConnections)
            {
                try
                {
                    await SendToConnectionAsync(connection, new { type = "notification", data = notification, timestamp = DateTime.Now });
                }
                catch
                {
                    // Connection may be closed, will be cleaned up
                }
            }
        }

        private async Task SendToConnectionAsync(WebSocketConnection connection, object data)
        {
            if (connection.WebSocket.State == WebSocketState.Open)
            {
                var message = JsonSerializer.Serialize(data);
                var bytes = Encoding.UTF8.GetBytes(message);
                await connection.WebSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
    }

    public class WebSocketConnection
    {
        public string ConnectionId { get; }
        public string UserId { get; }
        public WebSocket WebSocket { get; }
        public HashSet<string> Channels { get; }

        public WebSocketConnection(string connectionId, string userId, WebSocket webSocket)
        {
            ConnectionId = connectionId;
            UserId = userId;
            WebSocket = webSocket;
            Channels = new HashSet<string>();
        }
    }

    public class WebSocketMessage
    {
        public string? Type { get; set; }
        public string? Channel { get; set; }
        public object? Data { get; set; }
    }
} 