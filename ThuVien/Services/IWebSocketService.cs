using System.Net.WebSockets;

namespace ThuVien.Services
{
    public interface IWebSocketService
    {
        Task HandleWebSocketAsync(HttpContext context);
        Task SendMessageToUserAsync(string userId, string message);
        Task SendMessageToAllAsync(string message);
        Task SendNotificationAsync(string userId, object notification);
    }
} 