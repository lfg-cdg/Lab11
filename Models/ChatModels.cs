namespace BlazorApp.Models;

// Kind: "user" — обычное сообщение, "system" — от сервера, "private" — личное
public record ChatMessage(
    string Room,
    string From,
    string? FromId,
    string Text,
    DateTimeOffset SentAt,
    string Kind = "user",
    string? To = null);

// Пользователь онлайн: одно подключение к хабу (одна вкладка)
public record OnlineUser(
    string ConnectionId,
    string Name,
    string Room,
    string Transport,
    DateTimeOffset ConnectedAt);

// Событие приложения: товар добавлен, маршрут удалён и т.п.
public record AppEvent(string Source, string Text, DateTimeOffset At);
