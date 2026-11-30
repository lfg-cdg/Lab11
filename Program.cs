using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BlazorApp.Components;
using BlazorApp.Data;
using BlazorApp.Hubs;
using BlazorApp.Models;
using BlazorApp.Services;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.EntityFrameworkCore;

// Дробные числа выводим с точкой (55.7558), как и в прошлой работе
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Blazor Server: компоненты выполняются на сервере, интерфейс обновляется через SignalR
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Выводить кириллицу в HTML как есть, а не в виде &#x...; кодов
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

// Сервисы из предыдущих работ: хранилища в памяти, общие для всех пользователей — Singleton
builder.Services.AddSingleton<IProductRepository, ProductRepository>();
builder.Services.AddSingleton<DistanceService>();

// Сообщения пользователю — свои у каждого соединения, поэтому Scoped
builder.Services.AddScoped<NotificationService>();

// Счётчик подключённых пользователей
builder.Services.AddSingleton<OnlineTracker>();
builder.Services.AddSingleton<CircuitHandler>(sp => sp.GetRequiredService<OnlineTracker>());

// Лабораторная 10: собственный хаб SignalR — чат с комнатами и уведомления о событиях
builder.Services.AddSignalR(options =>
{
    // Подробный текст ошибок сервера отдаём клиенту только при разработке
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
});
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSingleton<ChatHistory>();
builder.Services.AddHostedService<DataChangeNotifier>();

// Лабораторная 11: база данных PostgreSQL в отдельном контейнере.
// Строка подключения передаётся через переменную окружения DB_CONNECTION,
// в сети Docker хост базы — имя контейнера (Host=db)
var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION")
    ?? "Host=localhost;Port=5432;Database=appdb;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddHostedService<DbInitializer>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Конечная точка хаба: /chathub (WebSocket, при недоступности — SSE или Long Polling)
app.MapHub<ChatHub>("/chathub");

// Лабораторная 11: чтение и добавление записей в базе данных
app.MapGet("/items", async (AppDbContext db) =>
    await db.Items.OrderBy(i => i.Id).ToListAsync());

app.MapGet("/items/{id:int}", async (int id, AppDbContext db) =>
    await db.Items.FindAsync(id) is { } item ? Results.Ok(item) : Results.NotFound());

app.MapPost("/items", async (Item item, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(item.Name))
        return Results.BadRequest("Укажите название.");

    var created = new Item { Name = item.Name.Trim() };
    db.Items.Add(created);
    await db.SaveChangesAsync();
    return Results.Created($"/items/{created.Id}", created);
});

app.Run();
