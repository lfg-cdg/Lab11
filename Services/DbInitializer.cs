using BlazorApp.Data;
using BlazorApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp.Services;

// Создаёт таблицу и начальные записи. Контейнер PostgreSQL стартует несколько секунд,
// поэтому пробуем подключиться повторно, а само приложение при этом уже работает.
public class DbInitializer(IServiceScopeFactory scopeFactory, ILogger<DbInitializer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= 30 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await db.Database.EnsureCreatedAsync(stoppingToken);
                if (!await db.Items.AnyAsync(stoppingToken))
                {
                    db.Items.AddRange(
                        new Item { Name = "Яблоко" },
                        new Item { Name = "Банан" },
                        new Item { Name = "Апельсин" });
                    await db.SaveChangesAsync(stoppingToken);
                }

                var host = db.Database.GetDbConnection().DataSource;
                logger.LogInformation("База данных готова ({Host}), записей в Items: {Count}",
                    host, await db.Items.CountAsync(stoppingToken));
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("База данных недоступна (попытка {Attempt}/30): {Error}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }
}
