using BlazorApp.Models;
using BlazorApp.Services;
using Microsoft.AspNetCore.Http.Connections.Features;
using Microsoft.AspNetCore.SignalR;

namespace BlazorApp.Hubs;

// Хаб чата. Hub<IChatClient> — типизированный: вызовы клиентов проверяет компилятор.
// Экземпляр хаба создаётся заново на каждый вызов, поэтому состояние хранится в Singleton-сервисах из DI.
public class ChatHub(PresenceTracker presence, ChatHistory history, ILogger<ChatHub> logger) : Hub<IChatClient>
{
    public const string DefaultRoom = "Общий";
    public const string ProductsRoom = "Товары";
    public const string RoutesRoom = "Маршруты";
    public static readonly string[] Rooms = [DefaultRoom, ProductsRoom, RoutesRoom];

    private const int MaxNameLength = 30;
    private const int MaxRoomLength = 30;
    private const int MaxTextLength = 500;

    public override async Task OnConnectedAsync()
    {
        // Имя передаётся в адресе подключения: /chathub?user=Аня
        var name = Context.GetHttpContext()?.Request.Query["user"].ToString().Trim() ?? "";
        if (name.Length == 0) name = "Гость-" + Context.ConnectionId[..4];
        if (name.Length > MaxNameLength) name = name[..MaxNameLength];

        // Каким транспортом подключился клиент: WebSockets, ServerSentEvents или LongPolling
        var transport = Context.Features.Get<IHttpTransportFeature>()?.TransportType.ToString() ?? "?";

        var user = presence.Add(Context.ConnectionId, name, DefaultRoom, transport);
        await Groups.AddToGroupAsync(Context.ConnectionId, DefaultRoom);
        logger.LogInformation("Подключение {Id}: {Name} ({Transport})", Context.ConnectionId, name, transport);

        await Clients.Caller.Welcome(user);
        await Clients.Caller.RoomHistory(DefaultRoom, history.Get(DefaultRoom));
        await Clients.OthersInGroup(DefaultRoom).UserJoined(DefaultRoom, name);
        await Clients.Others.UserConnected(name);
        await Clients.All.OnlineUsers(presence.GetAll());

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // exception == null — соединение закрыто (stop() на клиенте, закрытая вкладка); иначе — ошибка транспорта
        var user = presence.Remove(Context.ConnectionId);
        if (user is not null)
        {
            logger.LogInformation("Отключение {Id}: {Name} {Reason}", Context.ConnectionId, user.Name,
                exception is null ? "(соединение закрыто)" : "(ошибка: " + exception.Message + ")");

            // Из групп SignalR удаляет соединение сам, остаётся только оповестить остальных
            await Clients.Group(user.Room).UserLeft(user.Room, user.Name);
            await Clients.All.UserDisconnected(user.Name);
            await Clients.All.OnlineUsers(presence.GetAll());
        }

        await base.OnDisconnectedAsync(exception);
    }

    // Сообщение в текущую комнату — получают только участники группы
    public async Task SendMessage(string text)
    {
        var user = CurrentUser();
        var message = new ChatMessage(user.Room, user.Name, user.ConnectionId, CleanText(text), DateTimeOffset.UtcNow);
        history.Add(message);
        await Clients.Group(user.Room).ReceiveMessage(message);
    }

    // Личное сообщение одному подключению
    public async Task SendPrivate(string toConnectionId, string text)
    {
        var user = CurrentUser();
        if (toConnectionId == user.ConnectionId)
            throw new HubException("Нельзя отправить личное сообщение самому себе.");

        var target = presence.Get(toConnectionId)
            ?? throw new HubException("Получатель уже не в сети.");

        var message = new ChatMessage(user.Room, user.Name, user.ConnectionId, CleanText(text),
            DateTimeOffset.UtcNow, "private", target.Name);

        await Clients.Client(target.ConnectionId).ReceivePrivate(message);
        await Clients.Caller.ReceivePrivate(message); // копия отправителю
    }

    // Переход в другую комнату (группу). Возвращает итоговое имя комнаты — пример RPC с результатом
    public async Task<string> JoinRoom(string room)
    {
        var user = CurrentUser();
        room = CleanRoom(room);
        if (room == user.Room)
        {
            await Clients.Caller.RoomHistory(room, history.Get(room));
            return room;
        }

        var oldRoom = user.Room;
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, oldRoom);
        await Clients.Group(oldRoom).UserLeft(oldRoom, user.Name);

        presence.MoveTo(Context.ConnectionId, room);
        await Groups.AddToGroupAsync(Context.ConnectionId, room);
        await Clients.OthersInGroup(room).UserJoined(room, user.Name);

        await Clients.Caller.RoomHistory(room, history.Get(room));
        await Clients.All.OnlineUsers(presence.GetAll());
        return room;
    }

    public List<OnlineUser> GetOnlineUsers() => presence.GetAll();

    private OnlineUser CurrentUser() =>
        presence.Get(Context.ConnectionId) ?? throw new HubException("Подключение не зарегистрировано.");

    private static string CleanText(string? text)
    {
        text = text?.Trim() ?? "";
        if (text.Length == 0) throw new HubException("Пустое сообщение.");
        if (text.Length > MaxTextLength) throw new HubException($"Сообщение длиннее {MaxTextLength} символов.");
        return text;
    }

    private static string CleanRoom(string? room)
    {
        room = room?.Trim() ?? "";
        if (room.Length == 0) throw new HubException("Укажите название комнаты.");
        if (room.Length > MaxRoomLength) throw new HubException($"Название комнаты длиннее {MaxRoomLength} символов.");

        // «товары» и «Товары» — одна и та же стандартная комната (имена групп чувствительны к регистру)
        return Rooms.FirstOrDefault(r => string.Equals(r, room, StringComparison.OrdinalIgnoreCase)) ?? room;
    }
}
