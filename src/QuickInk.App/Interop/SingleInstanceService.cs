namespace QuickInk.App.Interop;

/// <summary>
/// Ensures a single tray instance of QuickInk runs per user session and signals it if launched again.
/// </summary>
public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = @"Local\QuickInk_SingleInstance_Mutex_v2";
    private const string EventName = @"Local\QuickInk_ToggleDraw_Event_v2";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _toggleEvent;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task? _listenerTask;

    public bool IsPrimaryInstance { get; }

    public event EventHandler? SecondInstanceSignaled;

    public SingleInstanceService()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        IsPrimaryInstance = createdNew;
        _toggleEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);

        if (IsPrimaryInstance)
        {
            _listenerTask = Task.Run(ListenLoop);
        }
    }

    public void SignalPrimaryInstance()
    {
        try
        {
            _toggleEvent.Set();
        }
        catch
        {
            // Ignore if primary is shutting down
        }
    }

    private void ListenLoop()
    {
        var handles = new WaitHandle[] { _toggleEvent, _cts.Token.WaitHandle };
        while (!_cts.IsCancellationRequested)
        {
            var signaled = WaitHandle.WaitAny(handles);
            if (signaled == 0)
            {
                SecondInstanceSignaled?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        try { _listenerTask?.Wait(500); } catch { }
        _cts.Dispose();
        _toggleEvent.Dispose();
        if (IsPrimaryInstance)
        {
            try { _mutex.ReleaseMutex(); } catch { }
        }
        _mutex.Dispose();
    }
}
