namespace PrismOverlay.Platform.Lifecycle;

/// <summary>
/// Enforces single-instance execution using a named Mutex and signals the running instance
/// via a named EventWaitHandle when a second launch occurs.
/// </summary>
public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = @"Local\Aether_SingleInstance_Mutex_v1";
    private const string ActivationEventName = @"Local\Aether_Activate_Event_v1";

    private Mutex? _mutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _registeredWait;
    private bool _isPrimary;

    public event EventHandler? SecondInstanceLaunched;

    public bool TryAcquirePrimary()
    {
        _mutex = new Mutex(true, MutexName, out _isPrimary);
        if (!_isPrimary)
        {
            return false;
        }

        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);
        _registeredWait = ThreadPool.RegisterWaitForSingleObject(
            _activateEvent,
            (_, timedOut) =>
            {
                if (!timedOut)
                {
                    SecondInstanceLaunched?.Invoke(this, EventArgs.Empty);
                }
            },
            null,
            Timeout.Infinite,
            false);

        return true;
    }

    public static void SignalExistingInstance()
    {
        try
        {
            using var ev = EventWaitHandle.OpenExisting(ActivationEventName);
            ev.Set();
        }
        catch
        {
            // Existing instance may be starting up or shutting down
        }
    }

    public void Dispose()
    {
        _registeredWait?.Unregister(null);
        _activateEvent?.Dispose();
        if (_isPrimary)
        {
            try { _mutex?.ReleaseMutex(); } catch { /* ignore */ }
        }
        _mutex?.Dispose();
    }
}
