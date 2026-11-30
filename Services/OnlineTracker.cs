using Microsoft.AspNetCore.Components.Server.Circuits;

namespace BlazorApp.Services;

// Считает открытые SignalR-соединения (circuit = одна вкладка браузера)
public class OnlineTracker : CircuitHandler
{
    private int _count;

    public int Count => _count;

    public event Action? Changed;

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _count);
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        Interlocked.Decrement(ref _count);
        Changed?.Invoke();
        return Task.CompletedTask;
    }
}
