namespace TimeZoneSwitcher.App.Services;

/// <summary>
/// Ensures only a single instance of TimeZoneSwitcher runs per user session
/// and signals the existing instance to restore its window if launched again.
/// </summary>
public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = @"Local\TimeZoneSwitcher.Windows.SingleInstance.Mutex";
    private const string EventName = @"Local\TimeZoneSwitcher.Windows.Activate.Event";

    private Mutex? _mutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _registeredWait;

    public event EventHandler? ActivateRequested;

    public bool TryAcquirePrimary()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            TrySignalExistingInstance();
            _mutex.Dispose();
            _mutex = null;
            return false;
        }

        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        _registeredWait = ThreadPool.RegisterWaitForSingleObject(
            _activateEvent,
            (_, _) => ActivateRequested?.Invoke(this, EventArgs.Empty),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);

        return true;
    }

    private static void TrySignalExistingInstance()
    {
        try
        {
            using var existing = EventWaitHandle.OpenExisting(EventName);
            existing.Set();
        }
        catch
        {
            // Ignore if existing event is not yet ready
        }
    }

    public void Dispose()
    {
        _registeredWait?.Unregister(null);
        _activateEvent?.Dispose();
        if (_mutex is not null)
        {
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
        }
    }
}
