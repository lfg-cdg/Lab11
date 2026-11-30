using BlazorApp.Hubs;
using BlazorApp.Models;
using Microsoft.AspNetCore.SignalR;

namespace BlazorApp.Services;

// Система уведомлений: изменения товаров и маршрутов рассылаются клиентам хаба.
// IHubContext позволяет отправлять сообщения из любого сервиса, а не только из методов хаба.
public class DataChangeNotifier(
    IProductRepository products,
    DistanceService distances,
    IHubContext<ChatHub, IChatClient> hub,
    ChatHistory history,
    ILogger<DataChangeNotifier> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        products.Activity += OnProductActivity;
        distances.Activity += OnRouteActivity;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        products.Activity -= OnProductActivity;
        distances.Activity -= OnRouteActivity;
        return Task.CompletedTask;
    }

    private void OnProductActivity(string text) => _ = PublishAsync(ChatHub.ProductsRoom, text);

    private void OnRouteActivity(string text) => _ = PublishAsync(ChatHub.RoutesRoom, text);

    private async Task PublishAsync(string room, string text)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;

            // Всем подключённым — в ленту событий
            await hub.Clients.All.Notify(new AppEvent(room, text, now));

            // Тематической комнате — системное сообщение (адресная рассылка группе)
            var message = new ChatMessage(room, "Система", null, text, now, "system");
            history.Add(message);
            await hub.Clients.Group(room).ReceiveMessage(message);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось разослать уведомление: {Text}", text);
        }
    }
}
