namespace BlazorApp.Services;

// Всплывающие сообщения («Товар добавлен» и т.п.) — замена TempData из Razor Pages.
// Scoped: у каждой вкладки (SignalR-соединения) свои сообщения.
public class NotificationService
{
    private CancellationTokenSource? _hideCts;

    public string? Message { get; private set; }
    public string Kind { get; private set; } = "success"; // класс Bootstrap: success, danger, info...

    public event Action? Changed;

    public void Show(string message, string kind = "success")
    {
        Message = message;
        Kind = kind;
        Changed?.Invoke();

        // Через 4 секунды сообщение скрывается само
        _hideCts?.Cancel();
        _hideCts = new CancellationTokenSource();
        var token = _hideCts.Token;
        _ = Task.Delay(4000, token).ContinueWith(_ => Clear(), token,
            TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
    }

    public void Clear()
    {
        Message = null;
        Changed?.Invoke();
    }
}
