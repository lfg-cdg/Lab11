using BlazorApp.Models;

namespace BlazorApp.Services;

// Последние сообщения каждой комнаты — их получает тот, кто входит в комнату
public class ChatHistory
{
    private const int Limit = 50;
    private readonly Dictionary<string, Queue<ChatMessage>> _rooms = new();
    private readonly object _lock = new();

    public void Add(ChatMessage message)
    {
        lock (_lock)
        {
            if (!_rooms.TryGetValue(message.Room, out var queue))
                _rooms[message.Room] = queue = new Queue<ChatMessage>();

            queue.Enqueue(message);
            if (queue.Count > Limit) queue.Dequeue();
        }
    }

    public List<ChatMessage> Get(string room)
    {
        lock (_lock) return _rooms.TryGetValue(room, out var queue) ? queue.ToList() : new();
    }
}
