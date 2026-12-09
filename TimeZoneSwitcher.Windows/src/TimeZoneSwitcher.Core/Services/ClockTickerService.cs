namespace TimeZoneSwitcher.Core.Services;

/// <summary>
/// Emits a 1-second tick aligned to wall-clock second boundaries to keep world clocks synchronized
/// without redundant timer wakeups.
/// </summary>
public sealed class ClockTickerService : IDisposable
{
    private readonly PeriodicTimer _timer;
    private readonly CancellationTokenSource _cts = new();
    private Task? _loopTask;

    public event EventHandler<DateTimeOffset>? Tick;

    public ClockTickerService()
    {
        _timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
    }

    public void Start()
    {
        if (_loopTask is not null)
            return;

        _loopTask = RunAsync(_cts.Token);
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            // Align to next whole second
            var now = DateTimeOffset.UtcNow;
            var delayMs = 1000 - now.Millisecond;
            if (delayMs > 15)
                await Task.Delay(delayMs, ct).ConfigureAwait(false);

            Tick?.Invoke(this, DateTimeOffset.UtcNow);

            while (await _timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                Tick?.Invoke(this, DateTimeOffset.UtcNow);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on disposal
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _timer.Dispose();
        _cts.Dispose();
    }
}
