using System.Collections.Concurrent;
using BlazorApp.Models;

namespace BlazorApp.Services;

// Кто сейчас в чате: ConnectionId → пользователь. Singleton — общий для всех вызовов хаба
public class PresenceTracker
{
    private readonly ConcurrentDictionary<string, OnlineUser> _users = new();

    public OnlineUser Add(string connectionId, string name, string room, string transport)
    {
        var user = new OnlineUser(connectionId, name, room, transport, DateTimeOffset.UtcNow);
        _users[connectionId] = user;
        return user;
    }

    public OnlineUser? Get(string connectionId) =>
        _users.TryGetValue(connectionId, out var user) ? user : null;

    public void MoveTo(string connectionId, string room)
    {
        if (_users.TryGetValue(connectionId, out var user))
            _users.TryUpdate(connectionId, user with { Room = room }, user);
    }

    public OnlineUser? Remove(string connectionId) =>
        _users.TryRemove(connectionId, out var user) ? user : null;

    public List<OnlineUser> GetAll() =>
        _users.Values.OrderBy(u => u.Name).ThenBy(u => u.ConnectedAt).ToList();
}
