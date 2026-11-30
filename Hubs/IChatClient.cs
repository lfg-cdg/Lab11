using BlazorApp.Models;

namespace BlazorApp.Hubs;

// Методы, которые сервер вызывает у клиента. Имена методов = имена событий в connection.on("...")
public interface IChatClient
{
    Task Welcome(OnlineUser me);
    Task ReceiveMessage(ChatMessage message);
    Task ReceivePrivate(ChatMessage message);
    Task RoomHistory(string room, IEnumerable<ChatMessage> messages);
    Task UserJoined(string room, string user);
    Task UserLeft(string room, string user);
    Task UserConnected(string user);
    Task UserDisconnected(string user);
    Task OnlineUsers(IEnumerable<OnlineUser> users);
    Task Notify(AppEvent appEvent);
}
