namespace Ebandeli.Services;

// Une seule instance d'Ebandeli par session : un second lancement demande à la première d'ouvrir son menu.
internal sealed class SingleInstance : IDisposable
{
    public const string DefaultName = @"Local\ebandeli.Launcher";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _show;
    private RegisteredWaitHandle? _listener;
    private bool _disposed;

    private SingleInstance(string name)
    {
        _mutex = new Mutex(false, name);
        try
        {
            IsFirst = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            // L'instance précédente s'est arrêtée sans libérer le verrou : il revient à celle-ci.
            IsFirst = true;
        }

        if (IsFirst)
        {
            _show = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".Show");
        }
        else if (EventWaitHandle.TryOpenExisting(name + ".Show", out var existing))
        {
            using (existing)
                existing.Set();
        }
    }

    public bool IsFirst { get; }

    // À appeler au démarrage, sur le fil qui libérera le verrou à la fermeture.
    public static SingleInstance Acquire(string name = DefaultName) => new(name);

    // onShow est appelé sur un fil du pool à chaque second lancement.
    public void Listen(Action onShow)
    {
        if (_show == null || _listener != null)
            return;
        _listener = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => onShow(), null, Timeout.Infinite, false);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _listener?.Unregister(null);
        _show?.Dispose();
        if (IsFirst)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Le verrou appartient à un autre fil : Windows le libérera à la fin du processus.
            }
        }
        _mutex.Dispose();
    }
}
