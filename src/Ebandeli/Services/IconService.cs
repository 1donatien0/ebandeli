using System.Collections.Concurrent;
using System.Windows.Media;
using System.Windows.Threading;

namespace Ebandeli.Services;

// Donne une icône à chaque entrée : d'abord une icône de remplacement, tout de suite,
// puis la vraie icône du programme, chargée en arrière-plan.
internal sealed class IconService : IDisposable
{
    private const string SettingsKey = "place:settings";

    private readonly Dispatcher _dispatcher;
    private readonly BlockingCollection<(AppEntry Entry, string Path)> _queue = new();
    private readonly ConcurrentQueue<(AppEntry Entry, ImageSource Icon)> _ready = new();
    private readonly DispatcherTimer _flush;
    private readonly Thread _thread;

    public IconService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _flush = new DispatcherTimer(TimeSpan.FromMilliseconds(40), DispatcherPriority.Background, (_, _) => Flush(), dispatcher);
        _flush.Start();
        // Le shell de Windows demande un fil STA pour lire les icônes.
        _thread = new Thread(Pump)
        {
            IsBackground = true,
            Name = "ebandeli.Icons"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    public PlaceholderIcons Placeholders { get; } = new();

    public void Request(AppEntry entry, string? path)
    {
        void Prime()
        {
            if (entry.Icon != null)
                return;
            entry.Icon = entry.Key == SettingsKey ? Placeholders.Gear() : Placeholders.Monogram(entry.Name);
        }

        if (_dispatcher.CheckAccess())
            Prime();
        else
            _dispatcher.BeginInvoke(Prime);

        if (!ShellIcons.CanLoad(path))
            return;
        try
        {
            _queue.Add((entry, path!));
        }
        catch (InvalidOperationException)
        {
            // Le service est fermé : l'icône de remplacement reste.
        }
    }

    private void Pump()
    {
        foreach (var item in _queue.GetConsumingEnumerable())
        {
            try
            {
                if (ShellIcons.Load(item.Path) is { } icon)
                    _ready.Enqueue((item.Entry, icon));
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }

    // Les icônes prêtes sont posées par petits paquets, pour que le menu reste fluide.
    private void Flush()
    {
        for (var count = 0; count < 24 && _ready.TryDequeue(out var item); count++)
            item.Entry.Icon = item.Icon;
    }

    public void Dispose()
    {
        _flush.Stop();
        _queue.CompleteAdding();
        _thread.Join(TimeSpan.FromSeconds(2));
    }
}
